using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// الصحة والدرع لأي كائن (لاعب أو بوت).
/// - الدرع يمتص الضرر أولاً، والباقي يذهب للصحة.
/// - أحداث: OnHealthChanged (للواجهة) و OnDied (للموت).
/// - يدعم إعادة الإحياء (Respawn) بإعادة الصحة والدرع.
/// </summary>
public class Health : MonoBehaviour
{
    [Header("القيم")]
    [Tooltip("أقصى صحة.")]
    public float maxHealth = 100f;
    [Tooltip("أقصى درع.")]
    public float maxArmor = 50f;
    [Tooltip("الدرع الابتدائي عند الولادة.")]
    public float startArmor = 25f;

    /// <summary>الصحة الحالية.</summary>
    public float CurrentHealth { get; private set; }
    /// <summary>الدرع الحالي.</summary>
    public float CurrentArmor { get; private set; }
    /// <summary>هل الكائن ميت؟</summary>
    public bool IsDead { get; private set; }

    /// <summary>يُستدعى عند أي تغير في الصحة أو الدرع (للواجهة وأشرطة الصحة).</summary>
    public UnityEvent OnHealthChanged = new UnityEvent();
    /// <summary>يُستدعى مرة واحدة عند الموت.</summary>
    public UnityEvent OnDied = new UnityEvent();
    /// <summary>يُستدعى عند تلقي ضرر (بمقدار الضرر) — لمقاطعة العلاج واهتزاز الشاشة.</summary>
    public UnityEvent<float> OnDamaged = new UnityEvent<float>();
    /// <summary>وقت آخر ضرر تلقاه الكائن (لتجديد الدرع/العلاج بعد الأمان).</summary>
    public float LastDamageTime { get; private set; }

    private void Awake()
    {
        ResetHealth();
    }

    /// <summary>يعيد الصحة والدرع إلى القيم الابتدائية ويلغي حالة الموت.</summary>
    public void ResetHealth()
    {
        CurrentHealth = maxHealth;
        CurrentArmor = startArmor;
        IsDead = false;
        OnHealthChanged.Invoke();
    }

    /// <summary>يأخذ ضرراً: الدرع يمتص أولاً، ثم الصحة. إن مات يُطلق حدث الموت.</summary>
    /// <param name="damage">مقدار الضرر.</param>
    /// <param name="attacker">من أطلق الضرر (اختياري، لمعرفة القاتل).</param>
    public void TakeDamage(float damage, GameObject attacker = null)
    {
        if (IsDead || damage <= 0f) return;
        LastDamageTime = Time.time;
        float remaining = damage;
        if (CurrentArmor > 0f)
        {
            float absorbed = Mathf.Min(CurrentArmor, remaining);
            CurrentArmor -= absorbed;
            remaining -= absorbed;
        }
        CurrentHealth -= remaining;
        OnHealthChanged.Invoke();
        OnDamaged.Invoke(damage);
        if (CurrentHealth <= 0f)
        {
            CurrentHealth = 0f;
            IsDead = true;
            OnHealthChanged.Invoke();
            OnDied.Invoke();
        }
    }

    /// <summary>هل مرّ وقت كافٍ منذ آخر ضرر (للشفاء/التجدد بعد الأمان)؟</summary>
    public bool IsOutOfCombat(float safeSeconds)
    {
        return Time.time - LastDamageTime > safeSeconds;
    }

    /// <summary>يشفي صحة (لا تتجاوز الحد الأقصى).</summary>
    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        OnHealthChanged.Invoke();
    }

    /// <summary>يضيف درعاً (لا يتجاوز الحد الأقصى).</summary>
    public void AddArmor(float amount)
    {
        if (IsDead || amount <= 0f) return;
        CurrentArmor = Mathf.Min(maxArmor, CurrentArmor + amount);
        OnHealthChanged.Invoke();
    }
}
