using UnityEngine;

/// <summary>
/// قنبلة يدوية:
/// - تُرمى بقوس فيزيائي (Rigidbody + جاذبية)، وتنفجر بعد زمن الفتيل.
/// - الانفجار يضرّ كل من في نصف قطر الانفجار، والضرر يقلّ مع البعد.
/// - مؤثرات الانفجار مبنية بالكود: وميض ضوئي + جسيمات برتقالية + صوت.
/// - لا تضرّ صاحبها بنفس قوة العدو (ضرر ذاتي مخفّف) حتى لا تكون عقاباً قاسياً.
/// - تُنشأ عبر Grenade.Create (لا تحتاج Prefab).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Grenade : MonoBehaviour
{
    [Header("الانفجار")]
    [Tooltip("زمن الفتيل بالثواني قبل الانفجار.")]
    public float fuseTime = 2.5f;
    [Tooltip("الضرر الأقصى في مركز الانفجار.")]
    public float damage = 80f;
    [Tooltip("نصف قطر الانفجار بالمتر.")]
    public float blastRadius = 6f;
    [Tooltip("مضاعف الضرر الذاتي على صاحب القنبلة (0.5 = نصف الضرر).")]
    public float selfDamageMultiplier = 0.5f;

    private GameObject owner;
    private float explodeAt;
    private bool exploded;
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.useGravity = true;
            body.mass = 0.5f;
        }
        explodeAt = Time.time + fuseTime;
    }

    private void Update()
    {
        if (!exploded && Time.time >= explodeAt) Explode();
    }

    /// <summary>ينشئ قنبلة في موضع مع سرعة ابتدائية (تُرمى من اللاعب أو البوت).</summary>
    public static Grenade Create(Vector3 origin, Vector3 velocity, GameObject owner, float damage, float radius)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Grenade";
        go.transform.position = origin;
        go.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.material = new Material(Shader.Find("Standard"));
            r.material.color = new Color(0.15f, 0.4f, 0.15f);
        }
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.velocity = velocity;
        rb.useGravity = true;
        Grenade grenade = go.AddComponent<Grenade>();
        grenade.owner = owner;
        grenade.damage = damage;
        grenade.blastRadius = radius;
        // القنبلة لا تصطدم بصاحبها فور الرمي.
        Collider col = go.GetComponent<Collider>();
        if (col != null && owner != null)
        {
            Collider ownerCol = owner.GetComponent<Collider>();
            if (ownerCol != null) Physics.IgnoreCollision(col, ownerCol);
        }
        return grenade;
    }

    /// <summary>عند الاصطدام بسطح: تقصير الفتيل قليلاً (تنفجر أسرع بعد الارتطام).</summary>
    private void OnCollisionEnter(Collision collision)
    {
        if (exploded) return;
        if (body != null) body.velocity *= 0.4f;
        explodeAt = Mathf.Min(explodeAt, Time.time + 0.8f);
    }

    /// <summary>الانفجار: ضرر متناقص مع البعد + مؤثرات + تدمير القنبلة.</summary>
    public void Explode()
    {
        if (exploded) return;
        exploded = true;
        Collider[] hits = Physics.OverlapSphere(transform.position, blastRadius);
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health == null || health.IsDead) continue;
            float distance = Vector3.Distance(transform.position, hit.transform.position);
            float falloff = 1f - Mathf.Clamp01(distance / blastRadius);
            float finalDamage = damage * (0.3f + 0.7f * falloff);
            // ضرر ذاتي مخفف على صاحب القنبلة.
            if (owner != null && health.gameObject == owner)
                finalDamage *= selfDamageMultiplier;
            health.TakeDamage(finalDamage, owner);
            // رقم ضرر عائم للاعب فقط عند إصابته لهدف.
            if (owner != null && owner.GetComponent<PlayerController>() != null && health.gameObject != owner)
            {
                if (DamageNumbers.Instance != null)
                    DamageNumbers.Instance.Spawn(hit.transform.position + Vector3.up * 1.5f, finalDamage, falloff > 0.8f);
                if (GameManager.Instance != null) GameManager.Instance.RegisterShotHit(finalDamage);
            }
        }
        SpawnExplosionEffects();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayExplosion();
        if (ScreenShake.Instance != null)
        {
            PlayerController pc = FindObjectOfType<PlayerController>();
            float dist = pc != null ? Vector3.Distance(transform.position, pc.transform.position) : blastRadius;
            ScreenShake.Instance.ShakeExplosion(dist, blastRadius * 2f);
        }
        Destroy(gameObject);
    }

    /// <summary>مؤثرات الانفجار: وميض ضوئي يتلاشى + جسيمات برتقالية مبنية بالكود.</summary>
    private void SpawnExplosionEffects()
    {
        GameObject flash = new GameObject("ExplosionFlash");
        flash.transform.position = transform.position;
        Light light = flash.AddComponent<Light>();
        light.color = new Color(1f, 0.6f, 0.2f);
        light.intensity = 6f;
        light.range = blastRadius * 2f;
        Destroy(flash, 0.4f);

        GameObject particles = new GameObject("ExplosionParticles");
        particles.transform.position = transform.position;
        ParticleSystem ps = particles.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.startLifetime = 0.7f;
        main.startSpeed = 8f;
        main.startSize = 0.5f;
        main.startColor = new Color(1f, 0.55f, 0.15f);
        main.maxParticles = 40;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 40) });
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;
        ps.Play();
        Destroy(particles, 1.5f);
    }
}
