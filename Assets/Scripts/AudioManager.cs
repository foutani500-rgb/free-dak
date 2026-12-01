using UnityEngine;

/// <summary>
/// مدير الصوت المركزي: مصدر صوت واحد مشترك لكل اللعبة.
/// - تجمع (Pool) من مصادر الصوت حتى تتداخل الأصوات دون انقطاع.
/// - كل المقاطع اختيارية: إن كان المقطع فارغاً لا يصدر صوت ولا يحدث خطأ.
/// - مستوى الصوت يأتي من SettingsManager ويُحفظ في PlayerPrefs.
/// لا توجد ملفات صوتية خارجية في المشروع؛ المقاطع خانات تُسند لاحقاً.
/// </summary>
public class AudioManager : MonoBehaviour
{
    /// <summary>النسخة الوحيدة من مدير الصوت.</summary>
    public static AudioManager Instance { get; private set; }

    [Header("حجم التجمع")]
    [Tooltip("عدد مصادر الصوت المتزامنة (8 تكفي للعبة).")]
    public int poolSize = 8;

    [Header("المقاطع العامة (اختيارية)")]
    [Tooltip("صوت الطلقة الافتراضي إن لم يكن للسلاح مقطع خاص.")]
    public AudioClip shootClip;
    [Tooltip("صوت إعادة التعبئة الافتراضي.")]
    public AudioClip reloadClip;
    [Tooltip("صوت إصابة الهدف.")]
    public AudioClip hitClip;
    [Tooltip("صوت الانفجار (قنبلة).")]
    public AudioClip explosionClip;
    [Tooltip("صوت التقاط غرض (ذخيرة/علاج/سلاح).")]
    public AudioClip pickupClip;
    [Tooltip("صوت خطوة (يُختار عشوائياً من القائمة).")]
    public AudioClip[] footstepClips;
    [Tooltip("صوت بدء/اكتمال العلاج.")]
    public AudioClip healClip;
    [Tooltip("صوت نقرة زر في الواجهة.")]
    public AudioClip clickClip;
    [Tooltip("صوت رمي القنبلة.")]
    public AudioClip throwClip;
    [Tooltip("صوت المخزن الفارغ.")]
    public AudioClip emptyClip;
    [Tooltip("صوت الفوز.")]
    public AudioClip victoryClip;
    [Tooltip("صوت الخسارة.")]
    public AudioClip defeatClip;

    /// <summary>مستوى الصوت العام 0..1.</summary>
    public float Volume { get; private set; }
    /// <summary>هل الصوت مكتوم؟</summary>
    public bool IsMuted { get; private set; }

    private AudioSource[] pool;
    private int poolIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Volume = PlayerPrefs.GetFloat("SR_Volume", 0.8f);
        Volume = Mathf.Clamp01(Volume);
        IsMuted = PlayerPrefs.GetInt("SR_Muted", 0) == 1;
        BuildPool();
    }

    /// <summary>ينشئ تجمع مصادر الصوت كأبناء لهذا الكائن.</summary>
    private void BuildPool()
    {
        if (poolSize < 1) poolSize = 1;
        pool = new AudioSource[poolSize];
        for (int i = 0; i < poolSize; i++)
        {
            GameObject go = new GameObject("AudioSource_" + i);
            go.transform.parent = transform;
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            pool[i] = src;
        }
        poolIndex = 0;
    }

    /// <summary>يعيد مصدر الصوت التالي في التجمع (تدوير دائري).</summary>
    private AudioSource NextSource()
    {
        if (pool == null || pool.Length == 0) return null;
        AudioSource src = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;
        return src;
    }

    /// <summary>يشغّل مقطعاً مرة واحدة بمستوى صوت معين (إن وُجد المقطع ولم يُكتم الصوت).</summary>
    public void PlayClip(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || IsMuted || Volume <= 0f) return;
        AudioSource src = NextSource();
        if (src == null) return;
        src.PlayOneShot(clip, Mathf.Clamp01(Volume * volumeScale));
    }

    /// <summary>صوت إطلاق سلاح: مقطع السلاح الخاص أولاً، ثم المقطع الافتراضي.</summary>
    public void PlayShoot(WeaponData weapon)
    {
        AudioClip clip = (weapon != null && weapon.shootClip != null) ? weapon.shootClip : shootClip;
        PlayClip(clip, 1f);
    }

    /// <summary>صوت إعادة تعبئة سلاح.</summary>
    public void PlayReload(WeaponData weapon)
    {
        AudioClip clip = (weapon != null && weapon.reloadClip != null) ? weapon.reloadClip : reloadClip;
        PlayClip(clip, 0.8f);
    }

    /// <summary>صوت المخزن الفارغ عند محاولة إطلاق بلا ذخيرة.</summary>
    public void PlayEmptyClick(WeaponData weapon)
    {
        AudioClip clip = (weapon != null && weapon.emptyClip != null) ? weapon.emptyClip : emptyClip;
        PlayClip(clip, 0.7f);
    }

    /// <summary>صوت إصابة هدف (علامة إصابة).</summary>
    public void PlayHit() { PlayClip(hitClip, 0.9f); }

    /// <summary>صوت انفجار قنبلة.</summary>
    public void PlayExplosion() { PlayClip(explosionClip, 1f); }

    /// <summary>صوت التقاط أي غرض من الأرض.</summary>
    public void PlayPickup() { PlayClip(pickupClip, 0.9f); }

    /// <summary>صوت خطوة: يختار مقطعاً عشوائياً من قائمة الخطوات.</summary>
    public void PlayFootstep(float speedNorm)
    {
        if (footstepClips == null || footstepClips.Length == 0) return;
        int index = Random.Range(0, footstepClips.Length);
        PlayClip(footstepClips[index], 0.35f + 0.4f * Mathf.Clamp01(speedNorm));
    }

    /// <summary>صوت العلاج (بدء أو اكتمال).</summary>
    public void PlayHeal() { PlayClip(healClip, 0.8f); }

    /// <summary>صوت نقرة زر.</summary>
    public void PlayClick() { PlayClip(clickClip, 0.7f); }

    /// <summary>صوت رمي قنبلة.</summary>
    public void PlayThrow() { PlayClip(throwClip, 0.9f); }

    /// <summary>صوت الفوز أو الخسارة.</summary>
    public void PlayMatchEnd(bool victory) { PlayClip(victory ? victoryClip : defeatClip, 1f); }

    /// <summary>يضبط مستوى الصوت ويحفظه.</summary>
    public void SetVolume(float volume)
    {
        Volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("SR_Volume", Volume);
        PlayerPrefs.Save();
    }

    /// <summary>يكتم الصوت أو يعيده ويحفظ الاختيار.</summary>
    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt("SR_Muted", muted ? 1 : 0);
        PlayerPrefs.Save();
    }
}
