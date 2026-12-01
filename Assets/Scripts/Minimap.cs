using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// الخريطة المصغرة (Minimap) ثنائية الأبعاد في أعلى الشاشة:
/// - دائرة/مربع صغير يعرض حدود الخريطة، وسهم اللاعب في المنتصف يدور معه،
///   ونقاط حمراء للبوتات (تظهر فقط إن شوهدوا مؤخراً أو أطلقوا النار)،
///   ونقاط ملونة للأغراض القريبة، ومؤشر الشمال (N).
/// - تُحدَّث كل 0.2 ثانية فقط (ليست كل إطار) لتوفير الأداء.
/// - تُبنى عناصر الواجهة بالكود تحت Canvas الموجود.
/// - يمكن إخفاؤها من الإعدادات (ShowMinimap).
/// </summary>
public class Minimap : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من الخريطة المصغرة.</summary>
    public static Minimap Instance { get; private set; }

    [Header("الخريطة")]
    [Tooltip("نصف حجم الخريطة بالمتر (الخريطة 60×60 تقريباً).")]
    public float mapHalfSize = 30f;
    [Tooltip("حجم لوحة الخريطة بالبكسل.")]
    public float panelSize = 150f;
    [Tooltip("الفاصل بين تحديثات الخريطة بالثواني.")]
    public float updateInterval = 0.2f;
    [Tooltip("مدة بقاء البوت ظاهراً بعد آخر مشاهدة/إطلاق نار.")]
    public float botVisibleDuration = 5f;

    private RectTransform panel;
    private RectTransform playerArrow;
    private RectTransform northLabel;
    private Dictionary<EnemyAI, RectTransform> botDots = new Dictionary<EnemyAI, RectTransform>();
    private Dictionary<EnemyAI, float> botLastSeen = new Dictionary<EnemyAI, float>();
    private List<RectTransform> pickupDots = new List<RectTransform>();
    private Transform playerTransform;
    private float nextUpdateTime;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildMinimapUI();
    }

    private void Update()
    {
        if (panel == null || !panel.gameObject.activeSelf) return;
        if (Time.time < nextUpdateTime) return;
        nextUpdateTime = Time.time + updateInterval;
        RefreshMinimap();
    }

    /// <summary>يبني لوحة الخريطة: خلفية داكنة + سهم اللاعب + حرف الشمال.</summary>
    private void BuildMinimapUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;
        GameObject panelGo = new GameObject("MinimapPanel");
        panelGo.transform.SetParent(canvas.transform, false);
        panel = panelGo.AddComponent<RectTransform>();
        panel.anchorMin = new Vector2(1f, 1f);
        panel.anchorMax = new Vector2(1f, 1f);
        panel.pivot = new Vector2(1f, 1f);
        panel.anchoredPosition = new Vector2(-12f, -12f);
        panel.sizeDelta = new Vector2(panelSize, panelSize);
        Image bg = panelGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);

        GameObject arrowGo = new GameObject("PlayerArrow");
        arrowGo.transform.SetParent(panel, false);
        playerArrow = arrowGo.AddComponent<RectTransform>();
        playerArrow.sizeDelta = new Vector2(18f, 18f);
        playerArrow.anchoredPosition = Vector2.zero;
        Image arrowImg = arrowGo.AddComponent<Image>();
        arrowImg.color = Color.green;

        GameObject northGo = new GameObject("NorthLabel");
        northGo.transform.SetParent(panel, false);
        northLabel = northGo.AddComponent<RectTransform>();
        northLabel.anchorMin = new Vector2(0.5f, 1f);
        northLabel.anchorMax = new Vector2(0.5f, 1f);
        northLabel.pivot = new Vector2(0.5f, 1f);
        northLabel.anchoredPosition = new Vector2(0f, -4f);
        northLabel.sizeDelta = new Vector2(24f, 24f);
        Text northText = northGo.AddComponent<Text>();
        northText.text = "N";
        northText.fontSize = 18;
        northText.alignment = TextAnchor.MiddleCenter;
        northText.color = Color.white;
        northText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    /// <summary>يسجّل اللاعب (يُستدعى من GameManager أو تلقائياً عند أول تحديث).</summary>
    public void SetPlayer(Transform player)
    {
        playerTransform = player;
    }

    /// <summary>يسجّل بوتاً في الخريطة (نقطة حمراء تظهر عند رؤيته).</summary>
    public void RegisterBot(EnemyAI bot)
    {
        if (bot == null || panel == null || botDots.ContainsKey(bot)) return;
        GameObject dotGo = new GameObject("BotDot_" + bot.botName);
        dotGo.transform.SetParent(panel, false);
        RectTransform rt = dotGo.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(10f, 10f);
        Image img = dotGo.AddComponent<Image>();
        img.color = Color.red;
        botDots[bot] = rt;
        botLastSeen[bot] = -100f;
        dotGo.SetActive(false);
    }

    /// <summary>يزيل بوتاً من الخريطة (عند موته).</summary>
    public void UnregisterBot(EnemyAI bot)
    {
        if (bot == null || !botDots.ContainsKey(bot)) return;
        Destroy(botDots[bot].gameObject);
        botDots.Remove(bot);
        botLastSeen.Remove(bot);
    }

    /// <summary>يُعلِم الخريطة أن بوتاً شوهد/أطلق ناراً فيحفظ وقت رؤيته.</summary>
    public void MarkBotSeen(EnemyAI bot)
    {
        if (bot == null || !botLastSeen.ContainsKey(bot)) return;
        botLastSeen[bot] = Time.time;
    }

    /// <summary>يضيف نقطة غرض (ذخيرة/علاج) إلى الخريطة بلون نوعه.</summary>
    public void RegisterPickup(Vector3 worldPos, PickupType type)
    {
        if (panel == null) return;
        GameObject dotGo = new GameObject("PickupDot");
        dotGo.transform.SetParent(panel, false);
        RectTransform rt = dotGo.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(7f, 7f);
        Image img = dotGo.AddComponent<Image>();
        img.color = type == PickupType.Ammo ? Color.green :
                    (type == PickupType.Health ? Color.white :
                    (type == PickupType.Armor ? Color.blue : Color.yellow));
        rt.anchoredPosition = WorldToMap(worldPos);
        pickupDots.Add(rt);
    }

    /// <summary>يحوّل إحداثيات العالم إلى إحداثيات داخل لوحة الخريطة.</summary>
    private Vector2 WorldToMap(Vector3 worldPos)
    {
        float half = panelSize / 2f;
        float x = Mathf.Clamp(worldPos.x / mapHalfSize, -1f, 1f) * half;
        float z = Mathf.Clamp(worldPos.z / mapHalfSize, -1f, 1f) * half;
        return new Vector2(x, z);
    }

    /// <summary>يحدّث مواقع السهم والنقاط (كل 0.2 ثانية).</summary>
    private void RefreshMinimap()
    {
        if (playerTransform == null)
        {
            PlayerController pc = FindObjectOfType<PlayerController>();
            if (pc != null) playerTransform = pc.transform;
            else return;
        }
        if (playerArrow != null)
            playerArrow.localRotation = Quaternion.Euler(0f, 0f, -playerTransform.eulerAngles.y);
        foreach (KeyValuePair<EnemyAI, RectTransform> pair in botDots)
        {
            if (pair.Key == null || pair.Value == null) continue;
            bool visible = pair.Key.IsAlive && Time.time - botLastSeen[pair.Key] < botVisibleDuration;
            pair.Value.gameObject.SetActive(visible);
            if (visible) pair.Value.anchoredPosition = WorldToMap(pair.Key.transform.position);
        }
    }

    /// <summary>يُظهر أو يخفي الخريطة المصغرة (من الإعدادات).</summary>
    public void SetVisible(bool visible)
    {
        if (panel != null) panel.gameObject.SetActive(visible);
    }
}
