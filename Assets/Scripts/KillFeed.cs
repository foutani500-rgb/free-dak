using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// سجل القتل (Kill Feed):
/// - يعرض آخر 5 أحداث في أعلى الشاشة (قتلت X بسلاح Y، أو X قتل Y).
/// - كل سطر يتلاشى بعد 5 ثوانٍ ويُزال تلقائياً.
/// - اللوحة والنصوص تُبنى بالكود تحت Canvas الموجود (أو Canvas جديد إن لم يوجد).
/// </summary>
public class KillFeed : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من سجل القتل.</summary>
    public static KillFeed Instance { get; private set; }

    [Header("العرض")]
    [Tooltip("أقصى عدد أسطر ظاهرة في السجل.")]
    public int maxLines = 5;
    [Tooltip("مدة بقاء كل سطر بالثواني قبل التلاشي.")]
    public float lineLifetime = 5f;

    private List<Text> lines = new List<Text>();
    private List<float> lineAge = new List<float>();
    private RectTransform panel;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildPanel();
    }

    private void Update()
    {
        // تلاشي الأسطر القديمة وإزالتها.
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            lineAge[i] += Time.deltaTime;
            if (lineAge[i] >= lineLifetime)
            {
                Destroy(lines[i].gameObject);
                lines.RemoveAt(i);
                lineAge.RemoveAt(i);
            }
        }
    }

    /// <summary>يبني لوحة السجل في أعلى الشاشة تحت Canvas.</summary>
    private void BuildPanel()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("KillFeedCanvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();
        }
        GameObject panelGo = new GameObject("KillFeedPanel");
        panelGo.transform.SetParent(canvas.transform, false);
        panel = panelGo.AddComponent<RectTransform>();
        panel.anchorMin = new Vector2(0.5f, 1f);
        panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -10f);
        panel.sizeDelta = new Vector2(500f, 140f);
    }

    /// <summary>يضيف سطر قتل: القاتل قتل الضحية بسلاح معين.</summary>
    public void AddKill(string killer, string victim, string weaponName)
    {
        if (string.IsNullOrEmpty(killer)) killer = "مجهول";
        if (string.IsNullOrEmpty(victim)) victim = "مجهول";
        string line = killer + " قتل " + victim;
        if (!string.IsNullOrEmpty(weaponName)) line += " [" + weaponName + "]";
        AddLine(line, new Color(1f, 0.85f, 0.3f));
    }

    /// <summary>يضيف سطر حدث عام (رسالة نظام).</summary>
    public void AddEvent(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        AddLine(message, Color.white);
    }

    /// <summary>يضيف سطراً نصياً جديداً، ويحذف الأقدم إن تجاوز الحد.</summary>
    private void AddLine(string message, Color color)
    {
        if (panel == null) return;
        while (lines.Count >= maxLines)
        {
            Destroy(lines[0].gameObject);
            lines.RemoveAt(0);
            lineAge.RemoveAt(0);
        }
        GameObject lineGo = new GameObject("KillFeedLine");
        lineGo.transform.SetParent(panel, false);
        RectTransform rt = lineGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -lines.Count * 26f);
        rt.sizeDelta = new Vector2(500f, 24f);
        Text text = lineGo.AddComponent<Text>();
        text.text = message;
        text.fontSize = 18;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        lines.Add(text);
        lineAge.Add(0f);
    }
}
