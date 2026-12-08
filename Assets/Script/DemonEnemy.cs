using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Unified Enemy AI for Born After The End (Top-Down 2.5D Arena):
/// - DemonGuard: standar penjaga iblis (BosEnemy.controller)
/// - Skeleton: prajurit kerangka berkapak (Enemy.controller + Skeleton sprite sheet)
/// - BossDemonSlime: King Demon Slime Boss di Boss Arena dengan Cleave, Lava Dash,
///   dan Magma Cataclysm + Summon Skeleton saat HP &lt;= 50%.
/// </summary>
public class DemonEnemy : MonoBehaviour
{
    public enum EnemyArchetype
    {
        DemonGuard = 0,
        Skeleton = 1,
        BossDemonSlime = 2
    }

    [Header("=== ARCHETYPE & STATS ===")]
    [SerializeField] private EnemyArchetype archetype = EnemyArchetype.DemonGuard;
    [SerializeField] private int maxHp = 120;
    [SerializeField] private int currentHp = 120;
    [SerializeField] private float speed = 2.2f;
    [SerializeField] private int attackDamage = 12;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackRange = 1.35f;

    [Header("=== BOSS DEMON SLIME SKILLS ===")]
    [SerializeField] private float bossDashCooldown = 5.5f;
    [SerializeField] private float bossCataclysmCooldown = 8.5f;
    [SerializeField] private float bossDashSpeed = 13.5f;
    [SerializeField] private Sprite fxLavaPoolSprite;
    [SerializeField] private Sprite fxFireballSprite;
    [SerializeField] private Sprite fxSlashSprite;

    public bool IsDead { get; private set; }
    public bool IsDormant => isDormant;
    public EnemyArchetype Archetype => archetype;
    public int MaxHp => maxHp;
    public int CurrentHp => currentHp;
    public float HpNormalized => maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;
    public bool IsBoss => archetype == EnemyArchetype.BossDemonSlime;

    public event Action<DemonEnemy> OnDied;
    public event Action<Vector2> OnBossEnrageSummon;

    private GameObject player;
    private GameSceneManager manager;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;

    private float attackTimer = 0f;
    private float slowTimer = 0f;
    private float slowFactor = 1.0f;
    private float rootTimer = 0f;
    private bool isLevitating = false;
    private bool isDormant = false;
    private bool isEmerging = false;
    private bool isPerformingSkill = false;
    private static Sprite gravePitSprite;
    private static Sprite graveClodSprite;

    private float bossDashTimer = 3.0f;
    private float bossCataclysmTimer = 2.5f;
    private bool bossEnraged = false;

    private Color baseTint = Color.white;
    private Coroutine hitFlashCo;
    private static readonly RaycastHit2D[] steerHits = new RaycastHit2D[8];

    private GameObject hpBarRoot;
    private RectTransform hpFillRect;

    // Animator hashes for BosEnemy.controller
    private static readonly int HASH_IS_MOVING = Animator.StringToHash("isMoving");
    private static readonly int HASH_HIT       = Animator.StringToHash("Hit");
    private static readonly int HASH_DEATH     = Animator.StringToHash("Die");
    private static readonly int HASH_CLEAVE    = Animator.StringToHash("Cleave");
    private static readonly int HASH_ROAR      = Animator.StringToHash("Roar");

    // Animator hashes for Enemy.controller (Skeleton)
    private static readonly int HASH_XVEL      = Animator.StringToHash("xVelocity");
    private static readonly int HASH_SKEL_ATK  = Animator.StringToHash("attack");

    private void Awake()
    {
        rb   = GetComponent<Rigidbody2D>();
        sr   = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        if (sr != null) baseTint = sr.color;
        if (currentHp <= 0) currentHp = maxHp;
    }

    private void Start()
    {
        if (player == null)
        {
            player = GameObject.Find("Player_Aether");
            if (player == null) player = GameObject.FindWithTag("Player");
        }
        if (manager == null)
            manager = GameSceneManager.Instance ?? FindObjectOfType<GameSceneManager>();
    }

    public void Configure(
        EnemyArchetype kind,
        GameObject targetPlayer,
        GameSceneManager sceneManager,
        RuntimeAnimatorController controller,
        Sprite fallbackSprite,
        Sprite lavaPoolSpr = null,
        Sprite fireballSpr = null,
        Sprite slashSpr = null,
        bool dormant = false)
    {
        archetype = kind;
        player = targetPlayer;
        manager = sceneManager;
        isDormant = dormant;

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (anim == null) anim = GetComponent<Animator>();

        if (controller != null && anim != null)
            anim.runtimeAnimatorController = controller;
        if (fallbackSprite != null && sr != null)
            sr.sprite = fallbackSprite;

        if (lavaPoolSpr != null) fxLavaPoolSprite = lavaPoolSpr;
        if (fireballSpr != null) fxFireballSprite = fireballSpr;
        if (slashSpr != null) fxSlashSprite = slashSpr;

        if (kind == EnemyArchetype.Skeleton)
        {
            maxHp = 85;
            speed = 1.38f;
            attackDamage = 9;
            attackCooldown = 1.35f;
            attackRange = 1.20f;
            baseTint = Color.white;
            if (anim != null) anim.speed = 0.85f;
        }
        else if (kind == EnemyArchetype.BossDemonSlime)
        {
            maxHp = 950;
            speed = 2.85f;
            attackDamage = 18;
            attackCooldown = 1.55f;
            attackRange = 2.35f;
            // Warna iblis magma ungu-merah gelap khas King Demon Slime
            baseTint = new Color(1.06f, 0.72f, 0.96f, 1f);
            bossDashTimer = 2.8f;
            bossCataclysmTimer = 3.0f;
            bossEnraged = false;
            if (anim != null) anim.speed = 1.0f;
        }
        else
        {
            maxHp = 135;
            speed = 2.25f;
            attackDamage = 12;
            attackCooldown = 1.45f;
            attackRange = 1.40f;
            baseTint = Color.white;
            if (anim != null) anim.speed = 1.0f;
        }

        currentHp = maxHp;
        IsDead = false;
        isPerformingSkill = false;
        if (sr != null)
        {
            sr.color = baseTint;
            if (dormant && player != null)
                sr.flipX = (player.transform.position.x < transform.position.x);
        }
        if (rb != null) rb.gravityScale = 0f;

        if (!IsBoss)
            BuildOrUpdateWorldHPBar();
        else if (hpBarRoot != null)
            hpBarRoot.SetActive(false);
    }

    private void BuildOrUpdateWorldHPBar()
    {
        if (hpBarRoot == null)
        {
            hpBarRoot = new GameObject("HPBar_World");
            hpBarRoot.transform.SetParent(transform, false);

            float invScale = transform.localScale.y > 0.01f ? (1f / transform.localScale.y) : 1f;
            hpBarRoot.transform.localScale = new Vector3(invScale, invScale, 1f);
            hpBarRoot.transform.localPosition = new Vector3(0f, archetype == EnemyArchetype.Skeleton ? 0.62f : 1.05f, 0f);

            var c = hpBarRoot.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 290;

            var crt = hpBarRoot.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(1.15f, 0.14f);

            var bg = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(hpBarRoot.transform, false);
            var bgrt = bg.GetComponent<RectTransform>();
            bgrt.anchorMin = Vector2.zero;
            bgrt.anchorMax = Vector2.one;
            bgrt.offsetMin = Vector2.zero;
            bgrt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.08f, 0.04f, 0.14f, 0.90f);

            var border = bg.AddComponent<Outline>();
            border.effectColor = new Color(0.55f, 0.25f, 0.85f, 0.9f);
            border.effectDistance = new Vector2(0.02f, -0.02f);

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(hpBarRoot.transform, false);
            var fart = fillArea.GetComponent<RectTransform>();
            fart.anchorMin = Vector2.zero;
            fart.anchorMax = Vector2.one;
            fart.offsetMin = new Vector2(0.03f, 0.025f);
            fart.offsetMax = new Vector2(-0.03f, -0.025f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            hpFillRect = fill.GetComponent<RectTransform>();
            hpFillRect.anchorMin = Vector2.zero;
            hpFillRect.anchorMax = Vector2.one;
            hpFillRect.offsetMin = Vector2.zero;
            hpFillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.92f, 0.22f, 0.36f, 1f);
        }

        hpBarRoot.SetActive(true);
        RefreshWorldHPBar();
    }

    private void RefreshWorldHPBar()
    {
        if (hpFillRect != null)
            hpFillRect.anchorMax = new Vector2(HpNormalized, 1f);
    }

    public void Init(GameObject targetPlayer, GameSceneManager sceneManager)
    {
        player = targetPlayer;
        manager = sceneManager;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (anim == null) anim = GetComponent<Animator>();
        currentHp = maxHp;
        IsDead = false;
        if (sr != null) baseTint = sr.color;
    }

    public bool IsEmerging => isEmerging;

    public void SetDormant(bool value)
    {
        isDormant = value;
    }

    public void PlayGraveEmerge(float delay = 0f)
    {
        isDormant = false;
        isEmerging = true;
        StartCoroutine(GraveEmergeRoutine(delay));
    }

    private IEnumerator GraveEmergeRoutine(float delay)
    {
        EnsureGraveSprites();
        Vector3 finalPos = transform.position;
        Vector3 finalScale = transform.localScale;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        if (hpBarRoot != null) hpBarRoot.SetActive(false);
        if (sr != null)
        {
            if (player != null)
                sr.flipX = (player.transform.position.x < finalPos.x);
            sr.enabled = false;
        }

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        if (IsDead) yield break;

        int baseSort = Mathf.RoundToInt(-(finalPos.y - 0.65f) * 20f);

        // Retakan kuburan bercahaya ungu di tanah tepat di bawah kaki skeleton
        var pitGo = new GameObject("VFX_GravePit");
        pitGo.transform.position = new Vector3(finalPos.x, finalPos.y - 0.56f, 0f);
        pitGo.transform.localScale = new Vector3(0.25f, 0.25f, 1f);
        var pitSr = pitGo.AddComponent<SpriteRenderer>();
        pitSr.sprite = gravePitSprite;
        pitSr.color = new Color(0.95f, 0.72f, 1f, 0.95f);
        pitSr.sortingOrder = baseSort - 25;

        // Gundukan tanah depan untuk menutupi bagian kaki yang terpendam saat merangkak naik
        var moundGo = new GameObject("VFX_GraveMound");
        moundGo.transform.position = new Vector3(finalPos.x, finalPos.y - 0.74f, 0f);
        moundGo.transform.localScale = new Vector3(1.1f, 0.58f, 1f);
        var moundSr = moundGo.AddComponent<SpriteRenderer>();
        moundSr.sprite = graveClodSprite;
        moundSr.color = new Color(0.18f, 0.13f, 0.24f, 0.96f);
        moundSr.sortingOrder = baseSort + 32;

        // Semburan pecahan tanah kuburan & arwah ungu saat tanah pecah terbuka
        for (int i = 0; i < 8; i++)
        {
            var clod = new GameObject("VFX_GraveClod");
            clod.transform.position = new Vector3(finalPos.x + UnityEngine.Random.Range(-0.42f, 0.42f), finalPos.y - 0.55f, 0f);
            float sc = UnityEngine.Random.Range(0.20f, 0.42f);
            clod.transform.localScale = new Vector3(sc, sc, 1f);
            var csr = clod.AddComponent<SpriteRenderer>();
            csr.sprite = graveClodSprite;
            csr.color = i % 2 == 0
                ? new Color(0.24f, 0.16f, 0.28f, 0.95f)
                : new Color(0.68f, 0.26f, 0.96f, 0.90f);
            csr.sortingOrder = baseSort + 35;
            Vector2 vel = new Vector2(UnityEngine.Random.Range(-1.8f, 1.8f), UnityEngine.Random.Range(2.4f, 4.6f));
            StartCoroutine(GraveParticleRoutine(clod, csr, vel, 0.55f));
        }

        manager?.CameraShake(0.12f, 0.16f);

        if (sr != null)
        {
            sr.enabled = true;
            sr.color = new Color(0.45f, 0.18f, 0.78f, 0.35f);
        }

        // Bangkit perlahan dari dalam tanah kuburan selama 0.72 detik
        float emergeDur = 0.72f;
        float t = 0f;
        while (t < emergeDur)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / emergeDur);
            float ease = 1f - Mathf.Pow(1f - p, 2.4f);

            float rattle = Mathf.Sin(p * 44f) * 0.045f * (1f - p);
            float yOffset = Mathf.Lerp(-0.62f, 0f, ease);
            transform.position = new Vector3(finalPos.x + rattle, finalPos.y + yOffset, finalPos.z);

            float sy = p < 0.85f
                ? Mathf.Lerp(0.14f, 1.07f, p / 0.85f)
                : Mathf.Lerp(1.07f, 1.00f, (p - 0.85f) / 0.15f);
            float sx = Mathf.Lerp(0.72f, 1.00f, ease);
            transform.localScale = new Vector3(finalScale.x * sx, finalScale.y * sy, finalScale.z);

            if (sr != null)
                sr.color = Color.Lerp(new Color(0.45f, 0.18f, 0.78f, 0.35f), baseTint, Mathf.Clamp01(p * 1.25f));

            if (pitGo != null)
            {
                float pitS = Mathf.Lerp(0.25f, 1.35f, Mathf.Min(1f, p * 2.2f));
                pitGo.transform.localScale = new Vector3(pitS, pitS * 0.65f, 1f);
                pitSr.color = new Color(0.95f, 0.72f, 1f, Mathf.Lerp(0.95f, 0f, Mathf.Max(0f, (p - 0.55f) / 0.45f)));
            }
            if (moundGo != null)
                moundSr.color = new Color(0.18f, 0.13f, 0.24f, Mathf.Lerp(0.96f, 0f, Mathf.Max(0f, (p - 0.6f) / 0.4f)));

            yield return null;
        }

        transform.position = finalPos;
        transform.localScale = finalScale;
        if (sr != null) sr.color = baseTint;
        if (col != null) col.enabled = true;
        if (hpBarRoot != null && !IsBoss) hpBarRoot.SetActive(true);
        if (pitGo != null) Destroy(pitGo);
        if (moundGo != null) Destroy(moundGo);

        isEmerging = false;
    }

    private IEnumerator GraveParticleRoutine(GameObject go, SpriteRenderer gsr, Vector2 vel, float dur)
    {
        float t = 0f;
        Color start = gsr.color;
        while (t < dur && go != null)
        {
            float dt = Time.deltaTime;
            t += dt;
            vel.y -= 11.5f * dt;
            go.transform.position += new Vector3(vel.x * dt, vel.y * dt, 0f);
            go.transform.Rotate(0f, 0f, 360f * dt);
            if (gsr != null)
                gsr.color = new Color(start.r, start.g, start.b, Mathf.Lerp(start.a, 0f, t / dur));
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private static void EnsureGraveSprites()
    {
        if (gravePitSprite == null)
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float nx = (x - 31.5f) / 31.5f;
                float ny = (y - 31.5f) / 31.5f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ang = Mathf.Atan2(ny, nx);
                float rim = Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.16f, 2f)) * (0.6f + 0.4f * Mathf.Sin(ang * 7f));
                float pit = Mathf.Clamp01(1f - r / 0.78f);
                Color col = r < 0.56f
                    ? new Color(0.05f, 0.02f, 0.09f, pit * 0.92f)
                    : Color.Lerp(new Color(0.32f, 0.08f, 0.56f, rim), new Color(0.88f, 0.52f, 1f, rim), rim);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            gravePitSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 42f);
        }

        if (graveClodSprite == null)
        {
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float nx = (x - 15.5f) / 15.5f;
                float ny = (y - 15.5f) / 15.5f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((0.92f - r) * 3.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            graveClodSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }
    }

    public void WakeUpBoss()
    {
        isDormant = false;
        if (IsBoss && anim != null && !IsDead)
            anim.SetTrigger(HASH_ROAR);
    }

    private void Update()
    {
        if (IsDead) return;

        float dt = Time.deltaTime;
        if (attackTimer > 0f) attackTimer -= dt;
        if (bossDashTimer > 0f) bossDashTimer -= dt;
        if (bossCataclysmTimer > 0f) bossCataclysmTimer -= dt;

        if (slowTimer > 0f)
        {
            slowTimer -= dt;
            if (slowTimer <= 0f) slowFactor = 1.0f;
        }
        if (rootTimer > 0f) rootTimer -= dt;
    }

    private void FixedUpdate()
    {
        if (IsDead || isDormant || isEmerging || isLevitating || rootTimer > 0f)
        {
            if (rb != null) rb.velocity = Vector2.zero;
            SetAnimMoving(false);
            return;
        }

        if (isPerformingSkill) return;

        if (player == null) return;

        Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
        float dist = toPlayer.magnitude;

        if (IsBoss && rootTimer <= 0f)
        {
            if (!bossEnraged && currentHp <= maxHp * 0.5f)
            {
                bossEnraged = true;
                StartCoroutine(BossMagmaCataclysmRoutine(true));
                return;
            }

            if (bossEnraged && bossCataclysmTimer <= 0f && dist <= 13f)
            {
                StartCoroutine(BossMagmaCataclysmRoutine(false));
                return;
            }

            if (bossDashTimer <= 0f && dist > 2.8f && dist <= 11.5f)
            {
                StartCoroutine(BossLavaDashRoutine());
                return;
            }
        }

        if (dist > attackRange)
        {
            Vector2 dir = dist > 0.001f ? toPlayer / dist : Vector2.right;
            dir = SteerAroundObstacles(dir);
            float spd = speed * slowFactor;
            if (rb != null) rb.velocity = dir * spd;

            SetAnimMoving(true);
            if (sr != null && Mathf.Abs(dir.x) > 0.05f)
                sr.flipX = (dir.x < 0f);
        }
        else
        {
            if (rb != null) rb.velocity = Vector2.zero;
            SetAnimMoving(false);

            if (sr != null && Mathf.Abs(toPlayer.x) > 0.05f)
                sr.flipX = (toPlayer.x < 0f);

            if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown;
                TriggerAttackAnim();
                if (IsBoss && fxSlashSprite != null)
                    SpawnSimpleBossFX((Vector2)transform.position + toPlayer.normalized * 1.2f, fxSlashSprite, 1.35f, 0.25f, new Color(1f, 0.45f, 0.2f, 0.9f));

                if (manager != null)
                    manager.PlayerTakeDamage(attackDamage);
            }
        }
    }

    private Vector2 SteerAroundObstacles(Vector2 desiredDir)
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, -0.15f);
        int hitCount = Physics2D.CircleCastNonAlloc(origin, 0.30f, desiredDir, steerHits, 0.72f);
        for (int i = 0; i < hitCount; i++)
        {
            var h = steerHits[i];
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.gameObject == gameObject) continue;
            if (h.collider.CompareTag("Player") || h.collider.CompareTag("Enemy")) continue;

            // Only steer if hitting head-on against a grave/pillar/tree collider
            if (Vector2.Dot(h.normal, desiredDir) < -0.25f)
            {
                Vector2 tangent = new Vector2(-h.normal.y, h.normal.x);
                if (Vector2.Dot(tangent, desiredDir) < 0f) tangent = -tangent;
                return Vector2.Lerp(desiredDir, tangent, 0.78f).normalized;
            }
        }
        return desiredDir;
    }

    // =========================================================================
    // BOSS DEMON SLIME TOP-DOWN SKILLS
    // =========================================================================
    private IEnumerator BossLavaDashRoutine()
    {
        isPerformingSkill = true;
        bossDashTimer = bossDashCooldown;
        if (rb != null) rb.velocity = Vector2.zero;
        SetAnimMoving(false);

        // Charge glow orange-violet
        if (sr != null) sr.color = new Color(1.4f, 0.5f, 0.2f, 1f);
        yield return new WaitForSeconds(0.26f);
        if (sr != null) sr.color = baseTint;

        if (IsDead || player == null) { isPerformingSkill = false; yield break; }

        Vector2 dashDir = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
        if (dashDir.sqrMagnitude < 0.01f) dashDir = Vector2.right;
        if (sr != null && Mathf.Abs(dashDir.x) > 0.05f) sr.flipX = dashDir.x < 0f;

        float elapsed = 0f;
        float dashDur = 0.34f;
        float poolCd = 0f;
        bool hitPlayerThisDash = false;

        while (elapsed < dashDur && !IsDead)
        {
            elapsed += Time.fixedDeltaTime;
            poolCd -= Time.fixedDeltaTime;

            if (rb != null) rb.velocity = dashDir * (bossDashSpeed * slowFactor);

            if (poolCd <= 0f)
            {
                poolCd = 0.11f;
                SpawnLavaHazardPool(transform.position);
            }

            if (!hitPlayerThisDash && player != null && Vector2.Distance(transform.position, player.transform.position) <= 1.85f)
            {
                hitPlayerThisDash = true;
                if (manager != null) manager.PlayerTakeDamage(attackDamage + 6);
                if (fxSlashSprite != null)
                    SpawnSimpleBossFX(player.transform.position, fxSlashSprite, 1.4f, 0.25f, new Color(1f, 0.55f, 0.15f, 0.95f));
            }

            yield return new WaitForFixedUpdate();
        }

        if (rb != null) rb.velocity = Vector2.zero;
        SpawnLavaHazardPool(transform.position);
        if (manager != null) manager.CameraShake(0.24f, 0.22f);

        yield return new WaitForSeconds(0.25f);
        isPerformingSkill = false;
    }

    private IEnumerator BossMagmaCataclysmRoutine(bool firstEnrage)
    {
        isPerformingSkill = true;
        bossCataclysmTimer = bossCataclysmCooldown;
        if (rb != null) rb.velocity = Vector2.zero;
        SetAnimMoving(false);

        if (anim != null) anim.SetTrigger(HASH_ROAR);
        if (sr != null) sr.color = new Color(1.5f, 0.35f, 0.55f, 1f);
        if (manager != null)
        {
            manager.CameraShake(0.32f, 0.36f);
            if (firstEnrage)
                manager.ShowSkillBanner("KING DEMON SLIME MENGAMUK! Magma Cataclysm!");
        }

        yield return new WaitForSeconds(0.45f);
        if (sr != null) sr.color = baseTint;
        if (IsDead) { isPerformingSkill = false; yield break; }

        if (firstEnrage)
            OnBossEnrageSummon?.Invoke(transform.position);

        // Lempar 6 bola magma radial + mengarah ke pemain
        Vector2 toPlayer = player != null
            ? ((Vector2)player.transform.position - (Vector2)transform.position).normalized
            : Vector2.left;
        float baseAng = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;

        for (int i = 0; i < 6; i++)
        {
            float ang = baseAng + (i - 2.5f) * 24f;
            float rad = ang * Mathf.Deg2Rad;
            Vector2 fdir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            StartCoroutine(MagmaProjectileRoutine((Vector2)transform.position + fdir * 0.9f, fdir));
        }

        yield return new WaitForSeconds(0.40f);
        isPerformingSkill = false;
    }

    private void SpawnLavaHazardPool(Vector2 pos)
    {
        if (fxLavaPoolSprite == null) return;
        GameObject pool = new GameObject("VFX_BossLavaPool");
        pool.transform.position = new Vector3(pos.x, pos.y - 0.35f, 0f);
        pool.transform.localScale = new Vector3(1.5f, 1.0f, 1f);
        var psr = pool.AddComponent<SpriteRenderer>();
        psr.sprite = fxLavaPoolSprite;
        psr.color = new Color(1f, 0.38f, 0.12f, 0.85f);
        psr.sortingOrder = -295;
        StartCoroutine(LavaPoolDamageRoutine(pool, psr));
    }

    private IEnumerator LavaPoolDamageRoutine(GameObject pool, SpriteRenderer psr)
    {
        float life = 2.0f;
        float tick = 0.25f;
        float elapsed = 0f;
        while (elapsed < life && pool != null)
        {
            elapsed += Time.deltaTime;
            tick -= Time.deltaTime;
            if (tick <= 0f)
            {
                tick = 0.5f;
                if (player != null && !IsDead && Vector2.Distance(pool.transform.position, player.transform.position) < 1.25f)
                    manager?.PlayerTakeDamage(8);
            }
            if (psr != null)
            {
                float a = elapsed > life - 0.5f ? Mathf.Lerp(0.85f, 0f, (elapsed - (life - 0.5f)) / 0.5f) : 0.85f;
                psr.color = new Color(1f, 0.38f, 0.12f, a);
            }
            yield return null;
        }
        if (pool != null) Destroy(pool);
    }

    private IEnumerator MagmaProjectileRoutine(Vector2 origin, Vector2 dir)
    {
        GameObject ball = new GameObject("VFX_BossMagmaBall");
        ball.transform.position = new Vector3(origin.x, origin.y, 0f);
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        ball.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        ball.transform.localScale = Vector3.one * 0.85f;

        var bsr = ball.AddComponent<SpriteRenderer>();
        bsr.sprite = fxFireballSprite != null ? fxFireballSprite : fxSlashSprite;
        bsr.color = new Color(1f, 0.45f, 0.18f, 0.96f);
        bsr.sortingOrder = 220;

        float life = 1.45f;
        float t = 0f;
        bool hit = false;
        while (t < life && ball != null)
        {
            t += Time.deltaTime;
            ball.transform.position += (Vector3)(dir * 7.8f * Time.deltaTime);
            if (!hit && player != null && Vector2.Distance(ball.transform.position, player.transform.position) < 0.95f)
            {
                hit = true;
                manager?.PlayerTakeDamage(14);
                SpawnLavaHazardPool(ball.transform.position);
                break;
            }
            yield return null;
        }
        if (ball != null) Destroy(ball);
    }

    private void SpawnSimpleBossFX(Vector2 pos, Sprite spr, float sc, float dur, Color col)
    {
        if (spr == null) return;
        GameObject go = new GameObject("VFX_BossSlash");
        go.transform.position = new Vector3(pos.x, pos.y + 0.3f, 0f);
        go.transform.localScale = Vector3.one * sc;
        var fsr = go.AddComponent<SpriteRenderer>();
        fsr.sprite = spr;
        fsr.color = col;
        fsr.sortingOrder = 215;
        StartCoroutine(FadeBossFX(fsr, dur));
    }

    private IEnumerator FadeBossFX(SpriteRenderer fsr, float dur)
    {
        float t = 0f;
        Color start = fsr.color;
        while (t < dur && fsr != null)
        {
            t += Time.deltaTime;
            fsr.color = new Color(start.r, start.g, start.b, Mathf.Lerp(start.a, 0f, t / dur));
            yield return null;
        }
        if (fsr != null) Destroy(fsr.gameObject);
    }

    // =========================================================================
    // ANIMATION HELPERS (Enemy.controller & BosEnemy.controller)
    // =========================================================================
    private void SetAnimMoving(bool moving)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;
        if (archetype == EnemyArchetype.Skeleton)
            anim.SetFloat(HASH_XVEL, moving ? 1f : 0f);
        else
            anim.SetBool(HASH_IS_MOVING, moving);
    }

    private void TriggerAttackAnim()
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;
        if (archetype == EnemyArchetype.Skeleton)
            anim.SetTrigger(HASH_SKEL_ATK);
        else
            anim.SetTrigger(HASH_CLEAVE);
    }

    // =========================================================================
    // TAKE DAMAGE & STATUS EFFECTS
    // =========================================================================
    public void TakeDamage(int amount, DamageType type, Vector2 knockback = default)
    {
        if (IsDead || isEmerging) return;
        if (isDormant) isDormant = false;

        currentHp = Mathf.Max(0, currentHp - amount);
        RefreshWorldHPBar();

        if (anim != null && archetype != EnemyArchetype.Skeleton)
            anim.SetTrigger(HASH_HIT);

        if (rb != null && knockback != Vector2.zero)
        {
            float kbMult = IsBoss ? 0.45f : 3f;
            rb.AddForce(knockback * kbMult, ForceMode2D.Impulse);
        }

        if (sr != null)
        {
            if (hitFlashCo != null) StopCoroutine(hitFlashCo);
            hitFlashCo = StartCoroutine(HitFlash());
        }

        if (currentHp <= 0)
            Die();
    }

    private IEnumerator HitFlash()
    {
        if (sr == null) yield break;
        sr.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        if (sr != null) sr.color = baseTint;
        hitFlashCo = null;
    }

    public void ApplySlow(float factor, float duration)
    {
        slowFactor = IsBoss ? Mathf.Max(0.65f, factor) : factor;
        slowTimer = duration;
    }

    public void ApplyRoot(float duration)
    {
        rootTimer = IsBoss ? duration * 0.4f : duration;
    }

    public void LevitateAndBind(float duration)
    {
        if (IsBoss)
        {
            ApplyRoot(duration * 0.45f);
            return;
        }
        StartCoroutine(LevitateRoutine(duration));
    }

    private IEnumerator LevitateRoutine(float duration)
    {
        isLevitating = true;
        if (rb != null) rb.gravityScale = 0f;

        Vector3 startPos = transform.position;
        Vector3 upPos = startPos + Vector3.up * 1.4f;

        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(startPos, upPos, t / 0.25f);
            yield return null;
        }

        yield return new WaitForSeconds(duration);

        t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(upPos, startPos, t / 0.25f);
            yield return null;
        }

        if (rb != null) rb.gravityScale = 0f;
        isLevitating = false;
    }

    // =========================================================================
    // DEATH
    // =========================================================================
    private void Die()
    {
        if (IsDead) return;
        IsDead = true;
        isPerformingSkill = false;

        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger(HASH_DEATH);
        if (rb != null) rb.velocity = Vector2.zero;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (hpBarRoot != null) hpBarRoot.SetActive(false);

        if (manager != null) manager.RewardEnemyKill(archetype, transform.position);
        OnDied?.Invoke(this);

        StartCoroutine(DeathFade());
    }

    private IEnumerator DeathFade()
    {
        yield return new WaitForSeconds(0.85f);

        float t = 0f;
        Color startC = sr != null ? sr.color : Color.white;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            if (sr != null)
                sr.color = new Color(startC.r, startC.g, startC.b, 1f - t / 0.5f);
            yield return null;
        }

        Destroy(gameObject);
    }

    // Harmless receivers for AnimationEvents baked in enemyAttack.anim
    public void DisableMovementAndJump() { }
    public void EnableMovementAndJump() { }
    public void DamageTargets() { }
}
