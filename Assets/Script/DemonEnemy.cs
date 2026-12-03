using System.Collections;
using UnityEngine;

/// <summary>
/// Demon Enemy AI for Born After The End.
/// Uses BosEnemy.controller with parameters:
///   Speed    (float)   — walk speed for blend tree
///   TakeHit  (trigger) — hit reaction animation
///   Death    (trigger) — death animation
///   Attack   (trigger) — cleave animation
/// </summary>
public class DemonEnemy : MonoBehaviour
{
    [Header("=== DEMON STATS ===")]
    [SerializeField] private int maxHp = 120;
    [SerializeField] private int currentHp = 120;
    [SerializeField] private float speed = 2.2f;
    [SerializeField] private int attackDamage = 12;
    [SerializeField] private float attackCooldown = 1.5f;

    public bool IsDead { get; private set; }

    // References set by GameSceneManager.SpawnInitialEnemies()
    private GameObject player;
    private GameSceneManager manager;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;              // ← BosEnemy.controller

    private float attackTimer = 0f;
    private float slowTimer   = 0f;
    private float slowFactor  = 1.0f;
    private float rootTimer   = 0f;
    private bool  isLevitating = false;

    // Animator parameter hashes (perf optimised for BosEnemy.controller)
    private static readonly int HASH_IS_MOVING = Animator.StringToHash("isMoving");
    private static readonly int HASH_HIT       = Animator.StringToHash("Hit");
    private static readonly int HASH_DEATH     = Animator.StringToHash("Die");
    private static readonly int HASH_CLEAVE    = Animator.StringToHash("Cleave");

    // =========================================================================
    // LIFECYCLE
    // =========================================================================
    private void Awake()
    {
        rb   = GetComponent<Rigidbody2D>();
        sr   = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        currentHp = maxHp;
    }

    private void Start()
    {
        // Fallback auto-find if Init() wasn't called
        if (player == null)
        {
            player = GameObject.Find("Player_Aether");
            if (player == null) player = GameObject.FindWithTag("Player");
        }
        if (manager == null)
            manager = GameSceneManager.Instance ?? FindObjectOfType<GameSceneManager>();
    }

    public void Init(GameObject targetPlayer, GameSceneManager sceneManager)
    {
        player  = targetPlayer;
        manager = sceneManager;

        if (rb   == null) rb   = GetComponent<Rigidbody2D>();
        if (sr   == null) sr   = GetComponent<SpriteRenderer>();
        if (anim == null) anim = GetComponent<Animator>();

        currentHp = maxHp;
        IsDead = false;
    }

    private void Update()
    {
        if (IsDead) return;

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (slowTimer   > 0f)
        {
            slowTimer -= Time.deltaTime;
            if (slowTimer <= 0f) slowFactor = 1.0f;
        }
        if (rootTimer > 0f) rootTimer -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        if (IsDead || isLevitating || rootTimer > 0f)
        {
            if (rb != null) rb.velocity = Vector2.zero;
            SetAnimMoving(false);
            return;
        }

        if (player == null) return;

        float dist = Vector2.Distance(transform.position, player.transform.position);

        if (dist > 1.2f)
        {
            // Chase player
            Vector2 dir = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
            float spd = speed * slowFactor;
            if (rb != null) rb.velocity = dir * spd;

            SetAnimMoving(true);

            // Flip sprite
            if (sr != null) sr.flipX = (dir.x < 0);
        }
        else
        {
            // In range — stop & attack
            if (rb != null) rb.velocity = Vector2.zero;
            SetAnimMoving(false);

            if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                TriggerAttackAnim();
                if (manager != null)
                    manager.PlayerTakeDamage(attackDamage);
            }
        }
    }

    // =========================================================================
    // ANIMATION HELPERS
    // =========================================================================
    private void SetAnimMoving(bool moving)
    {
        if (anim != null) anim.SetBool(HASH_IS_MOVING, moving);
    }

    private void TriggerAttackAnim()
    {
        if (anim != null) anim.SetTrigger(HASH_CLEAVE);
    }

    // =========================================================================
    // TAKE DAMAGE
    // =========================================================================
    public void TakeDamage(int amount, DamageType type, Vector2 knockback = default)
    {
        if (IsDead) return;

        currentHp -= amount;

        if (anim != null) anim.SetTrigger(HASH_HIT);

        if (rb != null && knockback != Vector2.zero)
            rb.AddForce(knockback * 3f, ForceMode2D.Impulse);

        // Hitstop flash
        if (sr != null)
            StartCoroutine(HitFlash());

        if (currentHp <= 0)
            Die();
    }

    private IEnumerator HitFlash()
    {
        if (sr == null) yield break;
        Color orig = sr.color;
        sr.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        if (sr != null) sr.color = orig;
    }

    // =========================================================================
    // STATUS EFFECTS
    // =========================================================================
    public void ApplySlow(float factor, float duration)
    {
        slowFactor = factor;
        slowTimer  = duration;
    }

    public void ApplyRoot(float duration)
    {
        rootTimer = duration;
    }

    public void LevitateAndBind(float duration)
    {
        StartCoroutine(LevitateRoutine(duration));
    }

    private IEnumerator LevitateRoutine(float duration)
    {
        isLevitating = true;
        if (rb != null) rb.gravityScale = 0f;

        Vector3 startPos = transform.position;
        Vector3 upPos    = startPos + Vector3.up * 1.5f;

        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(startPos, upPos, t / 0.3f);
            yield return null;
        }

        yield return new WaitForSeconds(duration);

        // Drop back
        t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(upPos, startPos, t / 0.3f);
            yield return null;
        }

        if (rb != null) rb.gravityScale = 1f;
        isLevitating = false;
    }

    // =========================================================================
    // DEATH
    // =========================================================================
    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        if (anim  != null) anim.SetTrigger(HASH_DEATH);
        if (rb    != null) rb.velocity = Vector2.zero;

        // Reward Resonance stack to player
        if (manager != null) manager.AddResonanceStack();

        StartCoroutine(DeathFade());
    }

    private IEnumerator DeathFade()
    {
        yield return new WaitForSeconds(0.8f);

        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            if (sr != null) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t / 0.5f);
            yield return null;
        }

        Destroy(gameObject);
    }
}
