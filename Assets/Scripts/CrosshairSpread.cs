using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// انتشار نقطة التصويب (Crosshair Spread):
/// - 4 خطوط حول نقطة المنتصف تتمدد مع الحركة وإطلاق النار،
///   وتنكمش عند الوقوف والتصويب (ADS).
/// - الانتشار يعكس دقة السلاح الفعلية: كلما زاد الانتشار قلّت الدقة.
/// - الخطوط تُبنى بالكود تحت كائن Crosshair الموجود (أو تُنشأ إن لم يوجد).
/// </summary>
public class CrosshairSpread : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من انتشار نقطة التصويب.</summary>
    public static CrosshairSpread Instance { get; private set; }

    [Header("الانتشار")]
    [Tooltip("الانتشار الابتدائي بالبكسل عند الوقوف.")]
    public float baseSpread = 8f;
    [Tooltip("أقصى انتشار بالبكسل.")]
    public float maxSpread = 42f;
    [Tooltip("كم يزيد الانتشار مع سرعة الحركة (لكل متر/ثانية).")]
    public float moveSpreadFactor = 2.5f;
    [Tooltip("كم يزيد الانتشار عند كل طلقة.")]
    public float fireSpreadKick = 6f;
    [Tooltip("مضاعف الانتشار عند التصويب (أصغر = أدق).")]
    public float adsSpreadMultiplier = 0.45f;
    [Tooltip("سرعة عودة الانتشار للطبيعي في الثانية.")]
    public float recoverySpeed = 30f;
    [Tooltip("طول كل خط من خطوط نقطة التصويب.")]
    public float lineLength = 12f;
    [Tooltip("سماكة الخطوط بالبكسل.")]
    public float lineThickness = 2f;

    /// <summary>الانتشار الحالي بالبكسل.</summary>
    public float CurrentSpread { get; private set; }

    private RectTransform[] lines = new RectTransform[4];
    private float fireSpread;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        CurrentSpread = baseSpread;
        BuildCrosshairLines();
    }

    private void Update()
    {
        // الانتشار الناتج عن إطلاق النار يتلاشى تدريجياً.
        fireSpread = Mathf.MoveTowards(fireSpread, 0f, recoverySpeed * Time.deltaTime);
        float target = ComputeTargetSpread();
        CurrentSpread = Mathf.MoveTowards(CurrentSpread, target, recoverySpeed * 2f * Time.deltaTime);
        UpdateLinePositions();
    }

    /// <summary>يبني 4 خطوط (أعلى/أسفل/يمين/يسار) حول نقطة المنتصف.</summary>
    private void BuildCrosshairLines()
    {
        GameObject crosshair = GameObject.Find("Crosshair");
        if (crosshair == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;
            crosshair = new GameObject("Crosshair");
            crosshair.transform.SetParent(canvas.transform, false);
            RectTransform rt = crosshair.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(100f, 100f);
        }
        for (int i = 0; i < 4; i++)
        {
            GameObject lineGo = new GameObject("CrosshairLine_" + i);
            lineGo.transform.SetParent(crosshair.transform, false);
            RectTransform rt = lineGo.AddComponent<RectTransform>();
            Image img = lineGo.AddComponent<Image>();
            img.color = Color.white;
            lines[i] = rt;
        }
    }

    /// <summary>يحسب الانتشار المستهدف من الحركة والإطلاق والتصويب.</summary>
    private float ComputeTargetSpread()
    {
        PlayerController pc = FindObjectOfType<PlayerController>();
        float moveSpeed = pc != null ? pc.Velocity.magnitude : 0f;
        float spread = baseSpread + moveSpeed * moveSpreadFactor + fireSpread;
        WeaponSystem weapons = pc != null ? pc.GetComponent<WeaponSystem>() : null;
        if (weapons != null && weapons.IsAiming)
            spread *= adsSpreadMultiplier;
        if (pc != null && pc.IsCrouching) spread *= 0.8f;
        return Mathf.Clamp(spread, baseSpread * adsSpreadMultiplier, maxSpread);
    }

    /// <summary>يُستدعى عند كل طلقة لزيادة الانتشار مؤقتاً.</summary>
    public void OnShotFired()
    {
        fireSpread = Mathf.Min(maxSpread, fireSpread + fireSpreadKick);
    }

    /// <summary>يضع الخطوط الأربعة حول المنتصف حسب الانتشار الحالي.</summary>
    private void UpdateLinePositions()
    {
        if (lines[0] == null) return;
        float gap = CurrentSpread;
        // أعلى: فوق المنتصف، وأسفل: تحته، ويمين/يسار كذلك.
        SetLine(lines[0], new Vector2(0f, gap + lineLength / 2f), new Vector2(lineThickness, lineLength));
        SetLine(lines[1], new Vector2(0f, -gap - lineLength / 2f), new Vector2(lineThickness, lineLength));
        SetLine(lines[2], new Vector2(gap + lineLength / 2f, 0f), new Vector2(lineLength, lineThickness));
        SetLine(lines[3], new Vector2(-gap - lineLength / 2f, 0f), new Vector2(lineLength, lineThickness));
    }

    private void SetLine(RectTransform line, Vector2 anchoredPos, Vector2 size)
    {
        if (line == null) return;
        line.anchoredPosition = anchoredPos;
        line.sizeDelta = size;
    }
}
