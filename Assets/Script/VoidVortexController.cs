using UnityEngine;

/// <summary>
/// Controller for Skill 3 (Void Surge):
/// - Moves forward across the arena
/// - Pulls nearby enemies towards the singularity vortex center (suction effect)
/// - Deals periodic Magic Damage ticks and explodes at the end of duration
/// </summary>
public class VoidVortexController : MonoBehaviour
{
    private Vector2 direction;
    private float speed;
    private float duration;
    private float pullRadius;
    private int damage;
    private bool empowered;
    private GameSceneManager manager;

    private float elapsed = 0f;
    private float tickTimer = 0f;

    public void Init(Vector2 dir, float spd, float dur, float radius, int dmg, bool emp, GameSceneManager mgr)
    {
        direction = dir;
        speed = spd;
        duration = dur;
        pullRadius = radius;
        damage = dmg;
        empowered = emp;
        manager = mgr;
    }

    public void Init(Vector2 dir, float spd, float dur, int dmg, float radius, GameSceneManager mgr)
    {
        Init(dir, spd, dur, radius, dmg, false, mgr);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        tickTimer += Time.deltaTime;

        // Travel forward
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        transform.Rotate(0f, 0f, 360f * Time.deltaTime);

        // Pull nearby enemies towards center (Suction)
        Collider2D[] inRange = Physics2D.OverlapCircleAll(transform.position, pullRadius);
        foreach (Collider2D col in inRange)
        {
            DemonEnemy enemy = col.GetComponent<DemonEnemy>();
            if (enemy != null && !enemy.IsDead)
            {
                Vector2 pullDir = ((Vector2)transform.position - (Vector2)enemy.transform.position).normalized;
                enemy.transform.position += (Vector3)(pullDir * 4.5f * Time.deltaTime);
            }
        }

        // Periodic damage ticks (every 0.4s)
        if (tickTimer >= 0.4f)
        {
            tickTimer = 0f;
            foreach (Collider2D col in inRange)
            {
                DemonEnemy enemy = col.GetComponent<DemonEnemy>();
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.TakeDamage(Mathf.CeilToInt(damage * 0.25f), empowered ? DamageType.True : DamageType.Magic, Vector2.zero);
                }
            }
        }

        if (elapsed >= duration)
        {
            ExplodeAndDestroy();
        }
    }

    private void ExplodeAndDestroy()
    {
        if (manager != null)
        {
            manager.TriggerCameraShake(0.18f, 0.25f);
        }
        Collider2D[] inRange = Physics2D.OverlapCircleAll(transform.position, pullRadius * 1.2f);
        foreach (Collider2D col in inRange)
        {
            DemonEnemy enemy = col.GetComponent<DemonEnemy>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(damage, empowered ? DamageType.True : DamageType.Magic, (enemy.transform.position - transform.position).normalized);
            }
        }
        Destroy(gameObject);
    }
}
