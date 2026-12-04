using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// =========================================================================================
/// BORN AFTER THE END - GameSceneManager v3
/// Protagonist: AETHER — White/Silver Hair, Purple Eyes, Dark Trenchcoat, Dark Katana
///
/// Skill set (LOCKED):
///   Passive  : Origin Resonance  — 5 stacks on kill → True Damage + Heal
///   Basic    : Void Slash         — 3-hit combo, Physical, Purple crescent VFX
///   Skill 1  : Shadow Step (5s)  — Dash + afterimages + Slow
///   Skill 2  : Dark Bind  (8s)   — Runic circle + chains + Root
///   Skill 3  : Shadow Blitz (12s) — Dimming anticipation + 2x dash pierce + mutilation finisher
///   Ultimate : Endless Oblivion (40s) — Time dilation + void sword rain + True Damage
///
/// Player.controller parameters used:
///   xVelocity  (float)  — horizontal speed magnitude
///   yVelocity  (float)  — vertical speed (unused in top-down but kept)
///   isGrounded (bool)   — always true for top-down
///   attack1    (trigger)
///   attack2    (trigger)
///   attack3    (trigger)
///   attackCombo(trigger)
///   dash       (trigger)
///   Die        (trigger)
/// =========================================================================================
/// </summary>
public class GameSceneManager : MonoBehaviour
{
    public static GameSceneManager Instance { get; private set; }

    // =========================================================================
    // 1. AETHER STATS
    // =========================================================================
    [Header("=== AETHER STATS ===")]
    [SerializeField] private string characterName = "Aether";
    [SerializeField] private int playerLevel = 1;
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int currentHealth = 100;
    [SerializeField] private int maxMana = 50;
    [SerializeField] private float currentMana = 50f;
    [SerializeField] private float manaRegenPerSecond = 3.5f;
    [SerializeField] private float moveSpeed = 5.0f;

    // =========================================================================
    // 2. PASSIVE: ORIGIN RESONANCE
    // =========================================================================
    [Header("=== PASSIVE: ORIGIN RESONANCE ===")]
    [SerializeField] private int resonanceStacks = 0;
    private const int MAX_RESONANCE_STACKS = 5;
    [SerializeField] private int resonanceEmpowerTrueDmg = 85;
    [SerializeField] private int resonanceEmpowerHeal = 25;

    // =========================================================================
    // 3. SKILLS
    // =========================================================================
    [Header("=== BASIC ATTACK: VOID SLASH ===")]
    [SerializeField] private int voidSlashDmg1 = 25;
    [SerializeField] private int voidSlashDmg2 = 35;
    [SerializeField] private int voidSlashDmg3 = 65;
    [SerializeField] private float attackRange = 2.4f;
    [SerializeField] private float comboResetTime = 0.85f;

    [Header("=== SKILL 1: SHADOW STEP (CD 5s) ===")]
    [SerializeField] private float skill1Cooldown = 5.0f;
    [SerializeField] private int skill1Damage = 45;
    [SerializeField] private float skill1DashSpeed = 16.0f;
    [SerializeField] private float skill1DashDuration = 0.22f;
    [SerializeField] private float skill1SlowDuration = 3.0f;

    [Header("=== SKILL 2: DARK BIND (CD 8s) ===")]
    [SerializeField] private float skill2Cooldown = 8.0f;
    [SerializeField] private int skill2ManaCost = 15;
    [SerializeField] private int skill2Damage = 75;
    [SerializeField] private float skill2Radius = 3.5f;
    [SerializeField] private float skill2RootDuration = 2.8f;

    [Header("=== SKILL 3: SHADOW BLITZ / MUTILATION (CD 12s) ===")]
    [SerializeField] private float skill3Cooldown = 12.0f;
    [SerializeField] private int skill3ManaCost = 20;
    [SerializeField] private int skill3Pierce1Damage = 45;
    [SerializeField] private int skill3Pierce2Damage = 55;
    [SerializeField] private int skill3FinisherDamage = 135;
    [SerializeField] private float skill3AnticipationDuration = 0.24f;
    [SerializeField] private float skill3Dash1Duration = 0.24f;
    [SerializeField] private float skill3Dash2Duration = 0.24f;
    [SerializeField] private float skill3FinisherSlashDuration = 0.20f;
    [SerializeField] private float skill3FinisherBlastDuration = 0.34f;
    [SerializeField] private float skill3LandingDuration = 0.20f;
    [SerializeField] private float skill3SearchRange = 10.0f;
    [SerializeField] private float skill3PassThroughOffset = 2.0f;
    [SerializeField] private float skill3DashHitRadius = 1.65f;
    [SerializeField] private float skill3FinisherRadius = 3.8f;
    [SerializeField] private float skill3FinisherScale = 1.45f;
    [SerializeField] private float skill3FinisherHitStop = 0.08f;

    [Header("=== ULTIMATE: ENDLESS OBLIVION (CD 40s) ===")]
    [SerializeField] private float ultimateCooldown = 40.0f;
    [SerializeField] private int ultimateManaCost = 35;
    [SerializeField] private int ultimateDamage = 280;
    [SerializeField] private float ultimateTimeDilation = 0.25f;
    [SerializeField] private float ultimateDuration = 2.8f;

    // =========================================================================
    // 4. SCENE REFERENCES
    // =========================================================================
    [Header("=== SCENE REFERENCES ===")]
    [SerializeField] public GameObject playerObject;
    [SerializeField] public SpriteRenderer playerSpriteRenderer;
    [SerializeField] public Rigidbody2D playerRigidbody;
    [SerializeField] public Animator playerAnimator;          // ← Player.controller
    [SerializeField] public Camera mainCamera;
    [SerializeField] public Transform enemyContainer;

    [Header("=== HUD ===")]
    [SerializeField] private Image portraitImage;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private Slider mpSlider;
    [SerializeField] private TextMeshProUGUI mpText;
    [SerializeField] private Image[] resonanceStarImages = new Image[5];

    [Header("=== SKILL BUTTONS ===")]
    [SerializeField] private Button btnAttack;
    [SerializeField] private Button btnSkill1;
    [SerializeField] private Image skill1CooldownOverlay;
    [SerializeField] private TextMeshProUGUI skill1CooldownText;
    [SerializeField] private Button btnSkill2;
    [SerializeField] private Image skill2CooldownOverlay;
    [SerializeField] private TextMeshProUGUI skill2CooldownText;
    [SerializeField] private Button btnSkill3;
    [SerializeField] private Image skill3CooldownOverlay;
    [SerializeField] private TextMeshProUGUI skill3CooldownText;
    [SerializeField] private Button btnUltimate;
    [SerializeField] private Image ultimateCooldownOverlay;
    [SerializeField] private TextMeshProUGUI ultimateCooldownText;
    [SerializeField] private TextMeshProUGUI skillNotificationBanner;

    // =========================================================================
    // 5. INTERNAL STATE
    // =========================================================================
    private float skill1Timer = 0f;
    private float skill2Timer = 0f;
    private float skill3Timer = 0f;
    private float ultimateTimer = 0f;

    private int comboStep = 0;
    private float lastAttackTime = -10f;
    private float attackElapsed = 0f;
    private bool queuedAttack = false;
    private bool isAttacking = false;
    private bool isDashing = false;
    private bool isJumpingPreview = false;
    private bool isWalking = false;
    private bool walkToggle = false;
    private bool isInvincible = false;
    private bool isDead = false;
    private bool isPaused = false;

    private Vector2 moveInput;
    private Vector2 smoothVelocity;
    private int facingDirection = 1;
    private Vector2 lastMoveDir = Vector2.down;

    private TextMeshProUGUI txtTestWalk;
    private Sprite shadowSprite;
    private Sprite crescentSprite;
    private Sprite runicCircleSprite;
    private Sprite dimVignetteSprite;
    private Sprite voidGateSprite;
    private Sprite voidBurstSprite;

    private AudioSource audioSource;

    // =========================================================================
    // LIFECYCLE
    // =========================================================================
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) { Destroy(gameObject); return; }

        EnsureAudioSource();
        EnsureProceduralSprites();
    }

    private void Start()
    {
        AutoFindSceneReferences();
        InitHUD();
        ShowSkillBanner(string.Empty);
        var testAnimPanel = GameObject.Find("TestAnim_Panel");
        if (testAnimPanel != null) testAnimPanel.SetActive(false);
        UpdateHUDValues();
        SpawnInitialEnemies();
    }

    private void Update()
    {
        if (isDead || isPaused) return;

        HandleInput();
        UpdateCooldowns();
        RegenerateMana();
        UpdateCameraFollow();
        UpdateHUDValues();
        UpdatePlayerAnimation();
    }

    private void FixedUpdate()
    {
        if (isDead || isDashing || isAttacking) return;
        HandleMovement();
    }

    // =========================================================================
    // AUTO-FIND REFERENCES
    // =========================================================================
    private void AutoFindSceneReferences()
    {
        if (playerObject == null)
            playerObject = GameObject.Find("Player_Aether");

        if (playerObject != null)
        {
            if (playerSpriteRenderer == null)
                playerSpriteRenderer = playerObject.GetComponent<SpriteRenderer>();
            if (playerRigidbody == null)
                playerRigidbody = playerObject.GetComponent<Rigidbody2D>();
            if (playerAnimator == null)
                playerAnimator = playerObject.GetComponent<Animator>();
        }

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (enemyContainer == null)
        {
            var ec = GameObject.Find("EnemyContainer");
            if (ec != null) enemyContainer = ec.transform;
        }

        // HUD auto-find
        TryFind(ref portraitImage,          "Img_Portrait");
        TryFind(ref levelText,              "Txt_Level");
        TryFind(ref nameText,               "Txt_Name");
        TryFind(ref hpSlider,               "Slider_HP");
        TryFind(ref hpText,                 "Txt_HP");
        TryFind(ref mpSlider,               "Slider_MP");
        TryFind(ref mpText,                 "Txt_MP");
        TryFind(ref skillNotificationBanner,"Banner_SkillNotification");

        TryFindBtn(ref btnAttack,  "Btn_VoidSlash");
        TryFindBtn(ref btnSkill1,  "Btn_ShadowStep");
        TryFindBtn(ref btnSkill2,  "Btn_DarkBind");
        TryFindBtn(ref btnSkill3,  "Btn_VoidSurge");
        TryFindBtn(ref btnUltimate,"Btn_EndlessOblivion");

        TryFindImg(ref skill1CooldownOverlay,  "Overlay_ShadowStep");
        TryFindImg(ref skill2CooldownOverlay,  "Overlay_DarkBind");
        TryFindImg(ref skill3CooldownOverlay,  "Overlay_VoidSurge");
        TryFindImg(ref ultimateCooldownOverlay,"Overlay_EndlessOblivion");

        TryFindTMP(ref skill1CooldownText,  "CD_ShadowStep");
        TryFindTMP(ref skill2CooldownText,  "CD_DarkBind");
        TryFindTMP(ref skill3CooldownText,  "CD_VoidSurge");
        TryFindTMP(ref ultimateCooldownText,"CD_EndlessOblivion");

        // Resonance stars
        for (int i = 0; i < 5; i++)
        {
            var go = GameObject.Find($"Star_{i}");
            if (go != null && i < resonanceStarImages.Length)
                resonanceStarImages[i] = go.GetComponent<Image>();
        }

        // Wire buttons
        if (btnAttack  != null) btnAttack .onClick.AddListener(PerformVoidSlash);
        if (btnSkill1  != null) btnSkill1 .onClick.AddListener(PerformShadowStep);
        if (btnSkill2  != null) btnSkill2 .onClick.AddListener(PerformDarkBind);
        if (btnSkill3  != null) btnSkill3 .onClick.AddListener(PerformShadowBlitz);
        if (btnUltimate!= null) btnUltimate.onClick.AddListener(PerformEndlessOblivion);

        // Wire Test Animation Toolbar buttons if present
        BindButton("Btn_TestCombo", PerformFullComboPreview);
        BindButton("Btn_TestJump",  PerformJumpPreview);
        BindButton("Btn_TestHit",   PerformTakeHitPreview);
        BindButton("Btn_TestWalk",  ToggleWalkMode);
        BindButton("Btn_TestReset", ResetPreviewResources);
        TryFindTMP(ref txtTestWalk, "Txt_TestWalk");

        // Assign procedural radial shadow sprite to Player's Shadow child
        if (playerObject != null && shadowSprite != null)
        {
            var sh = playerObject.transform.Find("Shadow");
            if (sh != null)
            {
                var shSr = sh.GetComponent<SpriteRenderer>();
                if (shSr != null && shSr.sprite == null)
                    shSr.sprite = shadowSprite;
            }
        }
    }

    private void BindButton(string goName, UnityEngine.Events.UnityAction action)
    {
        var go = GameObject.Find(goName);
        if (go == null) return;
        var b = go.GetComponent<Button>();
        if (b != null) b.onClick.AddListener(action);
    }

    // Helper find methods
    private void TryFind<T>(ref T field, string name) where T : Component
    {
        if (field != null) return;
        var go = GameObject.Find(name);
        if (go != null) field = go.GetComponent<T>();
    }
    private void TryFindBtn(ref Button field, string name)
    {
        if (field != null) return;
        var go = GameObject.Find(name);
        if (go != null) field = go.GetComponent<Button>();
    }
    private void TryFindImg(ref Image field, string name)
    {
        if (field != null) return;
        var go = GameObject.Find(name);
        if (go != null) field = go.GetComponent<Image>();
    }
    private void TryFindTMP(ref TextMeshProUGUI field, string name)
    {
        if (field != null) return;
        var go = GameObject.Find(name);
        if (go != null) field = go.GetComponent<TextMeshProUGUI>();
    }

    // =========================================================================
    // ANIMATION DRIVER
    // =========================================================================
    private void UpdatePlayerAnimation()
    {
        if (playerAnimator == null) return;

        if (!isJumpingPreview)
        {
            playerAnimator.SetBool("isGrounded", true);
            if (!isAttacking && !isDashing)
            {
                float animVel = 0f;
                if (moveInput.magnitude > 0.05f)
                    animVel = (isWalking || walkToggle) ? 0.5f : 1.0f;

                playerAnimator.SetFloat("xVelocity", animVel);
                playerAnimator.SetFloat("yVelocity", 0f);
                playerAnimator.SetFloat("moveX", lastMoveDir.x);
                playerAnimator.SetFloat("moveY", lastMoveDir.y);
            }
        }

        // Atur flipX sprite:
        // - Saat Idle / Walk / Run menghadap Atas atau Bawah, jangan mirror (flipX = false)
        //   agar animasi 4-arah (Up/Down) tidak tertimpa arah kiri/kanan.
        // - Saat menghadap Kiri/Kanan atau melakukan serangan/dash, mirror sesuai facing.
        if (playerSpriteRenderer != null)
        {
            bool usingVerticalSprite = !isAttacking && !isDashing && !isJumpingPreview
                                       && Mathf.Abs(lastMoveDir.y) > 0.5f;
            if (usingVerticalSprite)
                playerSpriteRenderer.flipX = false;
            else if (!isAttacking && !isDashing && !isJumpingPreview && Mathf.Abs(lastMoveDir.x) > 0.5f)
                playerSpriteRenderer.flipX = (lastMoveDir.x < 0f);
            else
                playerSpriteRenderer.flipX = (facingDirection < 0);
        }
    }

    private void UpdateCardinalFacing(float h, float v)
    {
        float absH = Mathf.Abs(h);
        float absV = Mathf.Abs(v);
        if (absH < 0.1f && absV < 0.1f) return; // Diam: pertahankan lastMoveDir terakhir

        if (absV > absH + 0.05f)
        {
            // Prioritas vertikal murni (Atas / Bawah)
            lastMoveDir = new Vector2(0f, Mathf.Sign(v));
        }
        else if (absH > absV + 0.05f)
        {
            // Prioritas horizontal murni (Kiri / Kanan)
            lastMoveDir = new Vector2(Mathf.Sign(h), 0f);
        }
        else
        {
            // Input diagonal: pertahankan sumbu kardinal yang sudah aktif jika masih ditekan
            if (Mathf.Abs(lastMoveDir.y) > 0.5f && Mathf.Sign(lastMoveDir.y) == Mathf.Sign(v))
                lastMoveDir = new Vector2(0f, Mathf.Sign(v));
            else if (Mathf.Abs(lastMoveDir.x) > 0.5f && Mathf.Sign(lastMoveDir.x) == Mathf.Sign(h))
                lastMoveDir = new Vector2(Mathf.Sign(h), 0f);
            else
                lastMoveDir = new Vector2(0f, Mathf.Sign(v));
        }
    }

    public void ToggleWalkMode()
    {
        walkToggle = !walkToggle;
        if (txtTestWalk != null)
            txtTestWalk.text = walkToggle ? "Mode: JALAN" : "Mode: LARI";
    }

    // =========================================================================
    // INPUT
    // =========================================================================
    private void HandleInput()
    {
        // Gerak menggunakan tombol Panah (Arrow Keys) agar W/A/S/D bebas khusus untuk Skill 1-4
        float h = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float v = (Input.GetKey(KeyCode.UpArrow)    ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        moveInput = new Vector2(h, v).normalized;
        isWalking = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (!isAttacking && !isDashing)
        {
            if (h > 0.1f) facingDirection = 1;
            else if (h < -0.1f) facingDirection = -1;

            UpdateCardinalFacing(h, v);
        }

        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Space) || (!pointerOverUI && Input.GetMouseButtonDown(0)))
            PerformVoidSlash();
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Alpha1))
            PerformShadowStep();
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.Alpha2))
            PerformDarkBind();
        else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Alpha3))
            PerformShadowBlitz();
        else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Alpha4))
            PerformEndlessOblivion();
        else if (Input.GetKeyDown(KeyCode.C))
            PerformFullComboPreview();
        else if (Input.GetKeyDown(KeyCode.Z))
            PerformJumpPreview();
        else if (Input.GetKeyDown(KeyCode.H))
            PerformTakeHitPreview();
        else if (Input.GetKeyDown(KeyCode.R))
            ResetPreviewResources();
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            TogglePause();
    }

    // =========================================================================
    // MOVEMENT
    // =========================================================================
    private void HandleMovement()
    {
        if (playerRigidbody == null) return;
        float activeSpeed = (isWalking || walkToggle) ? moveSpeed * 0.45f : moveSpeed;
        Vector2 targetVel = moveInput * activeSpeed;
        float accelRate = moveInput.magnitude > 0.05f ? 32f : 26f;
        smoothVelocity = Vector2.MoveTowards(smoothVelocity, targetVel, accelRate * Time.fixedDeltaTime);
        playerRigidbody.velocity = smoothVelocity;
    }

    // =========================================================================
    // ANIMATION SHOWCASE HELPERS (Walk / Jump / Fall / Land / Combo / Hit)
    // =========================================================================
    public void PerformFullComboPreview()
    {
        if (isDead || isAttacking || isDashing) return;
        if (playerAnimator != null)
            playerAnimator.SetTrigger("attackCombo");
        StartCoroutine(FullComboPreviewRoutine());
    }

    private IEnumerator FullComboPreviewRoutine()
    {
        isAttacking = true;
        queuedAttack = false;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        yield return new WaitForSeconds(0.18f);
        PlaySFX(SFXType.Slash);
        SpawnCrescentVFX(playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero);

        yield return new WaitForSeconds(0.24f);
        PlaySFX(SFXType.Slash);
        SpawnCrescentVFX(playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero);

        yield return new WaitForSeconds(0.36f);
        isAttacking = false;
    }

    public void PerformJumpPreview()
    {
        if (isDead || isJumpingPreview || isAttacking || isDashing) return;
        StartCoroutine(JumpPreviewRoutine());
    }

    private IEnumerator JumpPreviewRoutine()
    {
        isJumpingPreview = true;

        if (playerAnimator != null)
        {
            playerAnimator.SetBool("isGrounded", false);
            playerAnimator.SetFloat("yVelocity", 1f);
        }
        yield return new WaitForSeconds(0.44f);

        if (playerAnimator != null)
            playerAnimator.SetFloat("yVelocity", -1f);
        yield return new WaitForSeconds(0.42f);

        if (playerAnimator != null)
        {
            playerAnimator.SetBool("isGrounded", true);
            playerAnimator.SetFloat("yVelocity", 0f);
        }
        yield return new WaitForSeconds(0.35f);

        isJumpingPreview = false;
    }

    public void PerformTakeHitPreview()
    {
        if (isDead) return;
        PlaySFX(SFXType.Hurt);
        CameraShake(0.12f, 0.1f);
        if (playerAnimator != null)
            playerAnimator.SetTrigger("takeHit");
        if (playerSpriteRenderer != null)
            StartCoroutine(FlashRed());
    }

    public void ResetPreviewResources()
    {
        skill1Timer = 0f;
        skill2Timer = 0f;
        skill3Timer = 0f;
        ultimateTimer = 0f;
        currentMana = maxMana;
        currentHealth = maxHealth;
    }

    // =========================================================================
    // BASIC ATTACK: VOID SLASH (3-hit combo with input buffering)
    // =========================================================================
    public void PerformVoidSlash()
    {
        if (isDead || isDashing) return;

        // Buffer next combo hit if player clicks mid-swing
        if (isAttacking)
        {
            if (attackElapsed >= 0.14f)
                queuedAttack = true;
            return;
        }

        // Reset combo if too slow
        if (Time.time - lastAttackTime > comboResetTime)
            comboStep = 0;

        TriggerComboStep();
    }

    private void TriggerComboStep()
    {
        comboStep = (comboStep % 3) + 1;
        lastAttackTime = Time.time;
        queuedAttack = false;
        attackElapsed = 0f;

        if (moveInput.x > 0.1f) facingDirection = 1;
        else if (moveInput.x < -0.1f) facingDirection = -1;

        int dmg = comboStep == 1 ? voidSlashDmg1 : comboStep == 2 ? voidSlashDmg2 : voidSlashDmg3;
        string triggerName = comboStep == 1 ? "attack1" : comboStep == 2 ? "attack2" : "attack3";

        // Trigger animation
        if (playerAnimator != null)
            playerAnimator.SetTrigger(triggerName);

        // Apply resonance bonus
        if (resonanceStacks >= MAX_RESONANCE_STACKS)
        {
            dmg += resonanceEmpowerTrueDmg;
            HealPlayer(resonanceEmpowerHeal);
            resonanceStacks = 0;
        }

        StartCoroutine(AttackRoutine(dmg, DamageType.Physical, comboStep));
        PlaySFX(SFXType.Slash);
    }

    private IEnumerator AttackRoutine(int dmg, DamageType type, int step)
    {
        isAttacking = true;
        // Subtle forward step lunge for weighty feel
        if (playerRigidbody != null)
            playerRigidbody.velocity = new Vector2(facingDirection * (step == 3 ? 3.2f : 1.8f), 0f);
        smoothVelocity = Vector2.zero;

        float impactWait = 0.16f;
        float t = 0f;
        while (t < impactWait)
        {
            t += Time.deltaTime;
            attackElapsed += Time.deltaTime;
            yield return null;
        }

        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;

        Vector2 origin = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin + new Vector2(facingDirection * 0.6f, 0.5f), attackRange);
        foreach (var c in hits)
        {
            var enemy = c.GetComponent<DemonEnemy>();
            if (enemy != null && !enemy.IsDead)
                enemy.TakeDamage(dmg, type);
        }

        SpawnCrescentVFX(origin);

        float followWait = step == 3 ? 0.28f : 0.23f;
        t = 0f;
        while (t < followWait)
        {
            t += Time.deltaTime;
            attackElapsed += Time.deltaTime;
            yield return null;
        }

        isAttacking = false;
        if (queuedAttack && !isDead && !isDashing)
            TriggerComboStep();
    }

    // =========================================================================
    // SKILL 1: SHADOW STEP
    // =========================================================================
    public void PerformShadowStep()
    {
        if (isDead || isDashing || skill1Timer > 0f) return;

        isAttacking = false;
        queuedAttack = false;
        skill1Timer = skill1Cooldown;
        PlaySFX(SFXType.Dash);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill1");

        StartCoroutine(ShadowStepRoutine());
    }

    private IEnumerator ShadowStepRoutine()
    {
        isDashing = true;
        isInvincible = true;

        Vector2 dashDir = new Vector2(facingDirection, 0f);
        if (moveInput.magnitude > 0.1f) dashDir = moveInput;
        if (dashDir.x > 0.1f) facingDirection = 1;
        else if (dashDir.x < -0.1f) facingDirection = -1;

        if (playerRigidbody != null)
            playerRigidbody.velocity = dashDir * skill1DashSpeed;

        // Spawn 3 afterimage ghosts across the dash clip (0.48s total)
        for (int i = 0; i < 3; i++)
        {
            SpawnAfterimage();
            yield return new WaitForSeconds(0.07f);
        }

        yield return new WaitForSeconds(skill1DashDuration);

        if (playerRigidbody != null)
            playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        // Damage & slow enemies at landing position
        Vector2 pos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos, 1.8f);
        foreach (var c in hits)
        {
            var e = c.GetComponent<DemonEnemy>();
            if (e != null && !e.IsDead)
            {
                e.TakeDamage(skill1Damage, DamageType.Physical);
                e.ApplySlow(0.4f, skill1SlowDuration);
            }
        }

        yield return new WaitForSeconds(0.08f);
        isInvincible = false;
        isDashing = false;
    }

    // =========================================================================
    // SKILL 2: DARK BIND
    // =========================================================================
    public void PerformDarkBind()
    {
        if (isDead || isAttacking || skill2Timer > 0f) return;
        if (currentMana < skill2ManaCost) return;

        skill2Timer = skill2Cooldown;
        currentMana -= skill2ManaCost;
        PlaySFX(SFXType.DarkBind);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill2");

        StartCoroutine(DarkBindRoutine());
    }

    private IEnumerator DarkBindRoutine()
    {
        isAttacking = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 startPos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;

        // Cari musuh hidup terdekat untuk target teleport ke atasnya
        DemonEnemy nearestEnemy = null;
        float bestDist = 12f;
        foreach (var e in FindObjectsOfType<DemonEnemy>())
        {
            if (e == null || e.IsDead) continue;
            float d = Vector2.Distance(startPos, e.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                nearestEnemy = e;
            }
        }

        // Phase 1: Charge void orb di posisi awal (frame 0-2)
        yield return new WaitForSeconds(0.24f);

        // Tentukan titik impact (di posisi musuh jika ada, atau di depan Aether)
        Vector2 impactPos = nearestEnemy != null
            ? (Vector2)nearestEnemy.transform.position
            : new Vector2(
                Mathf.Clamp(startPos.x + facingDirection * 2.2f, -6.8f, 6.8f),
                Mathf.Clamp(startPos.y, -3.5f, 3.0f)
            );

        if (impactPos.x > startPos.x + 0.05f) facingDirection = 1;
        else if (impactPos.x < startPos.x - 0.05f) facingDirection = -1;

        // Jejak bayangan di tempat asal sebelum teleport
        SpawnAfterimage();

        // Phase 2: TELEPORT ke atas musuh sambil animasi terbang/halo (frame 3)
        Vector2 airPos = impactPos + new Vector2(0f, 1.65f);
        Collider2D playerCol = playerObject != null ? playerObject.GetComponent<Collider2D>() : null;
        if (playerCol != null) playerCol.enabled = false;
        if (playerObject != null) playerObject.transform.position = new Vector3(airPos.x, airPos.y, 0f);

        yield return new WaitForSeconds(0.20f);

        // Phase 3: BRUG! Terjun cepat menghantam ke bawah (frame 4)
        float slamTime = 0.06f;
        float elapsed = 0f;
        while (elapsed < slamTime)
        {
            elapsed += Time.deltaTime;
            if (playerObject != null)
            {
                Vector2 cur = Vector2.Lerp(airPos, impactPos, Mathf.Clamp01(elapsed / slamTime));
                playerObject.transform.position = new Vector3(cur.x, cur.y, 0f);
            }
            yield return null;
        }
        if (playerObject != null) playerObject.transform.position = new Vector3(impactPos.x, impactPos.y, 0f);
        if (playerCol != null) playerCol.enabled = true;

        // Efek hantaman: guncangan kamera + lingkaran runik + ledakan void burst
        CameraShake(0.28f, 0.24f);
        SpawnRunicCircleVFX(impactPos, skill2Radius);
        SpawnVoidBurstVFX(impactPos);

        // Damage + Root semua musuh di area impact
        Collider2D[] hits = Physics2D.OverlapCircleAll(impactPos, skill2Radius);
        foreach (var c in hits)
        {
            var e = c.GetComponent<DemonEnemy>();
            if (e != null && !e.IsDead)
            {
                Vector2 kb = ((Vector2)e.transform.position - impactPos).normalized;
                e.TakeDamage(skill2Damage, DamageType.Magic, kb * 1.5f);
                e.ApplyRoot(skill2RootDuration);
            }
        }

        // Phase 4: Recovery stance (frame 5)
        yield return new WaitForSeconds(0.30f);
        isInvincible = false;
        isAttacking = false;
    }

    // =========================================================================
    // SKILL 3: SHADOW BLITZ & MUTILATION (4-PHASE DASH + FINISHER)
    // =========================================================================
    public void PerformShadowBlitz()
    {
        if (isDead || isAttacking || isDashing || skill3Timer > 0f) return;
        if (currentMana < skill3ManaCost) return;

        skill3Timer = skill3Cooldown;
        currentMana -= skill3ManaCost;
        PlaySFX(SFXType.ShadowBlitz);
        Debug.Log("[Skill3] Shadow Blitz activated!");

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill3");

        Vector2 fallbackDir = new Vector2(facingDirection, 0f);
        if (moveInput.magnitude > 0.1f) fallbackDir = moveInput.normalized;

        StartCoroutine(ShadowBlitzRoutine(fallbackDir));
    }

    private DemonEnemy FindNearestLivingEnemy(Vector2 origin, float maxRange)
    {
        DemonEnemy nearest = null;
        float bestDist = maxRange;
        foreach (var e in FindObjectsOfType<DemonEnemy>())
        {
            if (e == null || e.IsDead) continue;
            float d = Vector2.Distance(origin, e.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                nearest = e;
            }
        }
        return nearest;
    }

    private IEnumerator ShadowBlitzRoutine(Vector2 fallbackDir)
    {
        isAttacking = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 startPos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        DemonEnemy targetEnemy = FindNearestLivingEnemy(startPos, skill3SearchRange);

        Vector2 dashDir = fallbackDir.sqrMagnitude > 0.01f ? fallbackDir.normalized : new Vector2(facingDirection, 0f);
        Vector2 targetCenter = startPos + dashDir * 2.2f;
        if (targetEnemy != null)
        {
            Vector2 toEnemy = (Vector2)targetEnemy.transform.position - startPos;
            targetCenter = targetEnemy.transform.position;
            if (toEnemy.sqrMagnitude > 0.01f)
                dashDir = toEnemy.normalized;
        }

        if (Mathf.Abs(dashDir.x) > 0.05f)
            facingDirection = dashDir.x >= 0f ? 1 : -1;

        // -----------------------------------------------------------------
        // FASE 1: Aba-aba & Efek Gelap (Anticipation / Telegraph) - 0.24s
        // Frame: Baris 1 Frame 1 (r1_f1)
        // -----------------------------------------------------------------
        SpriteRenderer dimSr = SpawnSkill3DimOverlay(0.58f);
        SpawnPurpleAnticipationFlash(startPos);
        yield return new WaitForSeconds(skill3AnticipationDuration);

        Collider2D playerCol = playerObject != null ? playerObject.GetComponent<Collider2D>() : null;
        if (playerCol != null) playerCol.enabled = false;

        // Hitung posisi belakang musuh & posisi balik ke depan musuh dalam batas arena
        Vector2 behindPos = targetCenter + dashDir * skill3PassThroughOffset;
        behindPos.x = Mathf.Clamp(behindPos.x, -6.8f, 6.8f);
        behindPos.y = Mathf.Clamp(behindPos.y, -3.5f, 3.0f);

        Vector2 frontPos = targetCenter - dashDir * Mathf.Max(1.35f, skill3PassThroughOffset * 0.78f);
        frontPos.x = Mathf.Clamp(frontPos.x, -6.8f, 6.8f);
        frontPos.y = Mathf.Clamp(frontPos.y, -3.5f, 3.0f);

        // -----------------------------------------------------------------
        // FASE 2: Dash Cepat + Tusukan Pertama (Menembus ke Belakang Musuh) - 0.24s
        // Frame: Baris 1 Frame 2-3 & Baris 2 Frame 1-4
        // -----------------------------------------------------------------
        yield return StartCoroutine(ExecutePierceDash(startPos, behindPos, skill3Dash1Duration, skill3Pierce1Damage, 0.14f, dashDir));

        // -----------------------------------------------------------------
        // FASE 3: Tusukan Kedua (Berbalik Arah dari Belakang ke Depan) - 0.24s
        // Balikkan arah hadap (flipX otomatis ikut berbalik) lalu tusuk balik!
        // -----------------------------------------------------------------
        facingDirection = -facingDirection;
        PlaySFX(SFXType.Slash);
        yield return StartCoroutine(ExecutePierceDash(behindPos, frontPos, skill3Dash2Duration, skill3Pierce2Damage, 0.16f, -dashDir));

        // -----------------------------------------------------------------
        // FASE 4: Finisher / Ledakan Tebasan Beruntun (Mutilation Effect)
        // 4a (0.20s): Baris 1 Frame 4-5 & Baris 3 Frame 1 (tebasan pembuka)
        // -----------------------------------------------------------------
        Vector2 finisherDir = (targetCenter - frontPos);
        if (Mathf.Abs(finisherDir.x) > 0.05f)
            facingDirection = finisherDir.x >= 0f ? 1 : -1;

        PlaySFX(SFXType.Slash);
        yield return new WaitForSeconds(skill3FinisherSlashDuration);

        // 4b (0.34s): Baris 2 Frame 5 & Baris 3 Frame 2-3 (Scale-Up 1.4x + Camera Shake + Hit-Stop)
        if (playerObject != null)
            playerObject.transform.localScale = Vector3.one * skill3FinisherScale;

        Vector2 finisherCenter = frontPos + new Vector2(facingDirection * 1.45f, 0.1f);
        if (targetEnemy != null && !targetEnemy.IsDead)
            finisherCenter = Vector2.Lerp(finisherCenter, (Vector2)targetEnemy.transform.position, 0.55f);

        float firstBurstDelay = skill3FinisherBlastDuration * 0.30f; // Sinkron dengan R3F2 pada t=1.02s
        yield return new WaitForSeconds(firstBurstDelay);

        // Dampak Finisher masif: Damage Ledakan Akhir + Camera Shake + Hit-Stop
        ApplyFinisherDamage(finisherCenter, skill3FinisherRadius, skill3FinisherDamage);
        CameraShake(0.42f, 0.35f);
        PlaySFX(SFXType.Ultimate);

        if (skill3FinisherHitStop > 0.005f)
        {
            Time.timeScale = 0.10f;
            yield return new WaitForSecondsRealtime(skill3FinisherHitStop);
            Time.timeScale = 1f;
        }

        yield return new WaitForSeconds(Mathf.Max(0.05f, skill3FinisherBlastDuration - firstBurstDelay));

        // 4c (0.20s): Baris 3 Frame 4 (Pose mendarat) -> kembalikan scale & pulihkan dimming
        if (playerObject != null)
            playerObject.transform.localScale = Vector3.one;

        if (dimSr != null)
            StartCoroutine(FadeAndDestroy(dimSr, skill3LandingDuration));

        yield return new WaitForSeconds(skill3LandingDuration);

        if (playerCol != null) playerCol.enabled = true;
        if (playerObject != null) playerObject.transform.localScale = Vector3.one;
        Time.timeScale = 1f;
        isInvincible = false;
        isAttacking = false;
    }

    private IEnumerator ExecutePierceDash(Vector2 fromPos, Vector2 toPos, float duration, int damage, float shakeMag, Vector2 moveDir)
    {
        HashSet<DemonEnemy> hitSet = new HashSet<DemonEnemy>();
        float elapsed = 0f;
        float ghostTimer = 0f;
        bool triggeredShake = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            Vector2 cur = Vector2.Lerp(fromPos, toPos, t);

            if (playerObject != null)
                playerObject.transform.position = new Vector3(cur.x, cur.y, 0f);

            ghostTimer += Time.deltaTime;
            if (ghostTimer >= 0.045f)
            {
                ghostTimer = 0f;
                SpawnAfterimage();
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(cur, skill3DashHitRadius);
            foreach (var c in hits)
            {
                var e = c.GetComponent<DemonEnemy>();
                if (e != null && !e.IsDead && hitSet.Add(e))
                {
                    e.TakeDamage(damage, DamageType.Physical, moveDir.normalized * 1.1f);
                    if (!triggeredShake)
                    {
                        triggeredShake = true;
                        CameraShake(shakeMag, 0.11f);
                    }
                }
            }
            yield return null;
        }

        if (playerObject != null)
            playerObject.transform.position = new Vector3(toPos.x, toPos.y, 0f);
    }

    private void ApplyFinisherDamage(Vector2 center, float radius, int damage)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (var c in hits)
        {
            var e = c.GetComponent<DemonEnemy>();
            if (e != null && !e.IsDead)
            {
                Vector2 kb = ((Vector2)e.transform.position - center).normalized;
                if (kb.sqrMagnitude < 0.01f) kb = new Vector2(facingDirection, 0f);
                e.TakeDamage(damage, DamageType.True, kb * 3.0f);
            }
        }
    }

    // =========================================================================
    // ULTIMATE: ENDLESS OBLIVION
    // =========================================================================
    public void PerformEndlessOblivion()
    {
        if (isDead || isAttacking || ultimateTimer > 0f) return;
        if (currentMana < ultimateManaCost) return;

        ultimateTimer = ultimateCooldown;
        currentMana -= ultimateManaCost;
        PlaySFX(SFXType.Ultimate);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("ultimate");

        StartCoroutine(EndlessOblivionRoutine());
    }

    private IEnumerator EndlessOblivionRoutine()
    {
        isAttacking = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        // Brief dramatic hit-stop dilation synced with startup frame
        Time.timeScale = ultimateTimeDilation;
        yield return new WaitForSecondsRealtime(0.28f);
        Time.timeScale = 1f;

        Vector2 pos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;

        // Spawn void gate VFX
        SpawnVoidGateVFX(pos + new Vector2(0f, 0.1f));

        // Levitate all enemies
        DemonEnemy[] enemies = FindObjectsOfType<DemonEnemy>();
        foreach (var e in enemies)
        {
            if (!e.IsDead)
                e.LevitateAndBind(ultimateDuration);
        }

        // Wait cleanly for remainder of 1.286s animation so player isn't frozen in Idle
        yield return new WaitForSeconds(0.65f);
        CameraShake(0.35f, 0.4f);

        foreach (var e in enemies)
        {
            if (e != null && !e.IsDead)
                e.TakeDamage(ultimateDamage, DamageType.True);
        }

        yield return new WaitForSeconds(0.55f);
        isInvincible = false;
        isAttacking = false;
    }

    // =========================================================================
    // RECEIVE DAMAGE
    // =========================================================================
    public void PlayerTakeDamage(int amount)
    {
        if (isInvincible || isDead) return;

        currentHealth = Mathf.Max(0, currentHealth - amount);
        CameraShake(0.15f, 0.12f);
        PlaySFX(SFXType.Hurt);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("takeHit");

        // Flash red
        if (playerSpriteRenderer != null)
            StartCoroutine(FlashRed());

        if (currentHealth <= 0)
            PlayerDie();
    }

    private IEnumerator FlashRed()
    {
        if (playerSpriteRenderer == null) yield break;
        playerSpriteRenderer.color = new Color(1f, 0.3f, 0.3f, 1f);
        yield return new WaitForSeconds(0.12f);
        playerSpriteRenderer.color = Color.white;
    }

    // =========================================================================
    // HEAL
    // =========================================================================
    public void HealPlayer(int amount)
    {
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    // =========================================================================
    // DEATH
    // =========================================================================
    private void PlayerDie()
    {
        isDead = true;

        if (playerAnimator != null)
            playerAnimator.SetTrigger("Die");

        PlaySFX(SFXType.Death);
        StartCoroutine(GameOverRoutine());
    }

    private IEnumerator GameOverRoutine()
    {
        yield return new WaitForSeconds(1.8f);
        SceneManager.LoadScene("Main Menu");
    }

    // =========================================================================
    // ORIGIN RESONANCE STACK
    // =========================================================================
    public void AddResonanceStack()
    {
        resonanceStacks = Mathf.Min(resonanceStacks + 1, MAX_RESONANCE_STACKS);
        UpdateResonanceUI();
    }

    private void UpdateResonanceUI()
    {
        for (int i = 0; i < resonanceStarImages.Length; i++)
        {
            if (resonanceStarImages[i] != null)
            {
                bool active = i < resonanceStacks;
                resonanceStarImages[i].color = active
                    ? new Color(0.75f, 0.4f, 1f, 1f)
                    : new Color(0.3f, 0.3f, 0.3f, 0.5f);
            }
        }
    }

    // =========================================================================
    // HUD
    // =========================================================================
    private void InitHUD()
    {
        if (hpSlider != null) { hpSlider.minValue = 0; hpSlider.maxValue = maxHealth; }
        if (mpSlider != null) { mpSlider.minValue = 0; mpSlider.maxValue = maxMana; }
        SetCDOverlay(skill1CooldownOverlay,   skill1CooldownText,   0f, skill1Cooldown);
        SetCDOverlay(skill2CooldownOverlay,   skill2CooldownText,   0f, skill2Cooldown);
        SetCDOverlay(skill3CooldownOverlay,   skill3CooldownText,   0f, skill3Cooldown);
        SetCDOverlay(ultimateCooldownOverlay, ultimateCooldownText, 0f, ultimateCooldown);
        UpdateResonanceUI();
    }

    private void UpdateHUDValues()
    {
        if (hpSlider != null) hpSlider.value = currentHealth;
        if (hpText  != null) hpText.text  = $"{currentHealth}/{maxHealth}";
        if (mpSlider != null) mpSlider.value = currentMana;
        if (mpText  != null) mpText.text  = $"{(int)currentMana}/{maxMana}";
        if (levelText!= null) levelText.text = $"Lv. {playerLevel}";
        if (nameText != null) nameText.text  = characterName;
    }

    private void UpdateCooldowns()
    {
        float dt = Time.deltaTime;

        skill1Timer    = Mathf.Max(0, skill1Timer    - dt);
        skill2Timer    = Mathf.Max(0, skill2Timer    - dt);
        skill3Timer    = Mathf.Max(0, skill3Timer    - dt);
        ultimateTimer  = Mathf.Max(0, ultimateTimer  - dt);

        SetCDOverlay(skill1CooldownOverlay,   skill1CooldownText,   skill1Timer,   skill1Cooldown);
        SetCDOverlay(skill2CooldownOverlay,   skill2CooldownText,   skill2Timer,   skill2Cooldown);
        SetCDOverlay(skill3CooldownOverlay,   skill3CooldownText,   skill3Timer,   skill3Cooldown);
        SetCDOverlay(ultimateCooldownOverlay, ultimateCooldownText, ultimateTimer, ultimateCooldown);
    }

    private void SetCDOverlay(Image overlay, TextMeshProUGUI label, float current, float max)
    {
        if (overlay != null)
        {
            bool active = current > 0.05f;
            overlay.enabled = active;
            overlay.fillAmount = (active && max > 0) ? current / max : 0f;
        }
        if (label != null)
            label.text = current > 0.05f ? current.ToString("F1") + "s" : "";
    }

    private void RegenerateMana()
    {
        currentMana = Mathf.Min(maxMana, currentMana + manaRegenPerSecond * Time.deltaTime);
    }

    // =========================================================================
    // CAMERA
    // =========================================================================
    private void UpdateCameraFollow()
    {
        if (mainCamera == null || playerObject == null) return;
        Vector3 target = playerObject.transform.position + new Vector3(0f, 0.45f, 0f);
        target.x = Mathf.Clamp(target.x * 0.45f, -1.6f, 1.6f);
        target.y = Mathf.Clamp(target.y * 0.45f, -0.8f, 0.8f);
        target.z = mainCamera.transform.position.z;
        mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, target, 8f * Time.deltaTime);
    }

    private Coroutine shakeCoroutine;
    public void CameraShake(float magnitude, float duration)
    {
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeRoutine(magnitude, duration));
    }

    public void TriggerCameraShake(float magnitude, float duration) => CameraShake(magnitude, duration);

    private IEnumerator ShakeRoutine(float mag, float dur)
    {
        if (mainCamera == null) yield break;
        Vector3 orig = mainCamera.transform.localPosition;
        float t = 0f;
        while (t < dur)
        {
            mainCamera.transform.localPosition = orig + (Vector3)Random.insideUnitCircle * mag;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        mainCamera.transform.localPosition = orig;
    }

    // =========================================================================
    // ENEMY SPAWNING
    // =========================================================================
    private void SpawnInitialEnemies()
    {
        // Enemies are pre-placed in scene hierarchy — just wire them
        DemonEnemy[] existing = FindObjectsOfType<DemonEnemy>();
        foreach (var e in existing)
            e.Init(playerObject, this);
    }

    // =========================================================================
    // VFX (PROCEDURAL)
    // =========================================================================
    private void EnsureProceduralSprites()
    {
        if (crescentSprite == null)
            crescentSprite = Resources.Load<Sprite>("Stage1/VFX/vfx_crescent");
        if (runicCircleSprite == null)
            runicCircleSprite = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (voidGateSprite == null)
            voidGateSprite = Resources.Load<Sprite>("Stage1/VFX/vfx_void_gate");
        if (voidBurstSprite == null)
            voidBurstSprite = Resources.Load<Sprite>("Stage1/VFX/vfx_void_burst");

        if (shadowSprite == null)
        {
            var tex = new Texture2D(64, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 31.5f;
                float dy = (y - 15.5f) / 15.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(0.05f, 0.02f, 0.1f, a * a * 0.65f));
            }
            tex.Apply();
            shadowSprite = Sprite.Create(tex, new Rect(0, 0, 64, 32), new Vector2(0.5f, 0.5f), 32f);
        }

        if (crescentSprite == null)
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float nx = (x - 31.5f) / 31.5f;
                float ny = (y - 31.5f) / 31.5f;
                float r1 = Mathf.Sqrt(nx * nx + ny * ny);
                float r2 = Mathf.Sqrt((nx + 0.35f) * (nx + 0.35f) + ny * ny);
                float mask = (r1 < 0.92f && r2 > 0.62f && nx > -0.15f) ? Mathf.Clamp01((0.92f - r1) * 4f) * Mathf.Clamp01((r2 - 0.62f) * 4f) : 0f;
                tex.SetPixel(x, y, new Color(0.85f, 0.55f, 1f, mask));
            }
            tex.Apply();
            crescentSprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 48f);
        }

        if (runicCircleSprite == null)
        {
            var tex = new Texture2D(96, 96, TextureFormat.RGBA32, false);
            for (int y = 0; y < 96; y++)
            for (int x = 0; x < 96; x++)
            {
                float nx = (x - 47.5f) / 47.5f;
                float ny = (y - 47.5f) / 47.5f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ang = Mathf.Atan2(ny, nx);
                float ring1 = Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.06f, 2f));
                float ring2 = Mathf.Exp(-Mathf.Pow((r - 0.58f) / 0.05f, 2f)) * (0.55f + 0.45f * Mathf.Sin(ang * 8f));
                float a = Mathf.Clamp01(ring1 + ring2 * 0.85f + Mathf.Clamp01(1f - r) * 0.12f);
                tex.SetPixel(x, y, new Color(0.7f, 0.35f, 1f, a));
            }
            tex.Apply();
            runicCircleSprite = Sprite.Create(tex, new Rect(0, 0, 96, 96), new Vector2(0.5f, 0.5f), 96f);
        }

        if (dimVignetteSprite == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color darkTint = new Color(0.03f, 0.01f, 0.08f, 1f);
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                tex.SetPixel(x, y, darkTint);
            tex.Apply();
            dimVignetteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        if (voidGateSprite == null)
        {
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float nx = (x - 63.5f) / 63.5f;
                float ny = (y - 63.5f) / 63.5f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ang = Mathf.Atan2(ny, nx);
                float ring = Mathf.Exp(-Mathf.Pow((r - 0.88f) / 0.05f, 2f));
                float spokes = Mathf.Exp(-Mathf.Pow((r - 0.55f) / 0.35f, 2f)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(ang * 6f)), 4f);
                float a = Mathf.Clamp01(ring + spokes * 0.7f + Mathf.Clamp01(1f - r) * 0.18f);
                tex.SetPixel(x, y, new Color(0.72f, 0.3f, 1f, a));
            }
            tex.Apply();
            voidGateSprite = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128f);
        }
    }

    private void SpawnCrescentVFX(Vector2 origin)
    {
        GameObject arc = new GameObject("VFX_Crescent");
        arc.transform.position = new Vector3(origin.x + facingDirection * 1.15f, origin.y + 0.85f, 0f);
        SpriteRenderer sr = arc.AddComponent<SpriteRenderer>();
        sr.sprite = crescentSprite;
        sr.color = new Color(1f, 1f, 1f, 0.92f);
        sr.sortingOrder = 10;
        arc.transform.localScale = new Vector3(1.1f * facingDirection, 1.1f, 1f);
        StartCoroutine(FadeAndDestroy(sr, 0.25f));
    }

    private void SpawnAfterimage()
    {
        if (playerObject == null) return;
        GameObject ghost = new GameObject("VFX_Afterimage");
        ghost.transform.position = playerObject.transform.position;
        ghost.transform.localScale = playerObject.transform.localScale;

        SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();
        if (playerSpriteRenderer != null)
        {
            sr.sprite  = playerSpriteRenderer.sprite;
            sr.flipX   = playerSpriteRenderer.flipX;
            sr.sortingOrder = playerSpriteRenderer.sortingOrder - 1;
        }
        sr.color = new Color(0.4f, 0.1f, 0.9f, 0.6f);
        StartCoroutine(FadeAndDestroy(sr, 0.3f));
    }

    private IEnumerator FadeAndDestroy(SpriteRenderer sr, float duration)
    {
        float t = 0f;
        Color start = sr.color;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (sr != null) sr.color = Color.Lerp(start, new Color(start.r, start.g, start.b, 0f), t / duration);
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }

    private void SpawnRunicCircleVFX(Vector2 center, float radius)
    {
        GameObject vfx = new GameObject("VFX_RunicCircle");
        vfx.transform.position = new Vector3(center.x, center.y, 0f);
        SpriteRenderer sr = vfx.AddComponent<SpriteRenderer>();
        sr.sprite = runicCircleSprite;
        sr.color = new Color(1f, 1f, 1f, 0.95f);
        sr.sortingOrder = 4;
        float size = Mathf.Max(0.8f, radius / 3.1f);
        vfx.transform.localScale = new Vector3(size, size, 1f);
        StartCoroutine(FadeAndDestroy(sr, 1.4f));
    }

    private SpriteRenderer SpawnSkill3DimOverlay(float targetAlpha)
    {
        if (dimVignetteSprite == null) return null;
        GameObject dimObj = new GameObject("VFX_Skill3DimOverlay");
        Vector3 camPos = mainCamera != null ? mainCamera.transform.position : Vector3.zero;
        dimObj.transform.position = new Vector3(camPos.x, camPos.y, 0f);
        dimObj.transform.localScale = new Vector3(40f, 24f, 1f);

        SpriteRenderer sr = dimObj.AddComponent<SpriteRenderer>();
        sr.sprite = dimVignetteSprite;
        sr.color = new Color(1f, 1f, 1f, 0f);
        sr.sortingOrder = 4;
        StartCoroutine(FadeInSprite(sr, targetAlpha, 0.14f));
        return sr;
    }

    private IEnumerator FadeInSprite(SpriteRenderer sr, float targetAlpha, float duration)
    {
        float t = 0f;
        while (t < duration && sr != null)
        {
            t += Time.unscaledDeltaTime;
            Color c = sr.color;
            c.a = Mathf.Lerp(0f, targetAlpha, Mathf.Clamp01(t / duration));
            sr.color = c;
            yield return null;
        }
    }

    private void SpawnPurpleAnticipationFlash(Vector2 pos)
    {
        Sprite flashSpr = crescentSprite;
        if (flashSpr == null) return;
        GameObject flash = new GameObject("VFX_Skill3Anticipation");
        flash.transform.position = new Vector3(pos.x, pos.y + 0.65f, 0f);
        SpriteRenderer sr = flash.AddComponent<SpriteRenderer>();
        sr.sprite = flashSpr;
        sr.color = new Color(0.85f, 0.35f, 1f, 0.75f);
        sr.sortingOrder = 11;
        flash.transform.localScale = Vector3.one * 0.65f;
        StartCoroutine(FadeAndDestroy(sr, 0.18f));
    }

    private void SpawnVoidGateVFX(Vector2 center)
    {
        GameObject gate = new GameObject("VFX_VoidGate");
        gate.transform.position = new Vector3(center.x, center.y, 0f);
        SpriteRenderer sr = gate.AddComponent<SpriteRenderer>();
        sr.sprite = voidGateSprite;
        sr.color = new Color(1f, 1f, 1f, 0.92f);
        sr.sortingOrder = 4;
        gate.transform.localScale = new Vector3(1.55f, 1.45f, 1f);
        StartCoroutine(ScaleAndDestroy(gate, 2.2f));
    }

    private void SpawnVoidBurstVFX(Vector2 center)
    {
        Sprite burstSpr = voidBurstSprite != null ? voidBurstSprite : voidGateSprite;
        if (burstSpr == null) return;
        GameObject burst = new GameObject("VFX_VoidBurst");
        burst.transform.position = new Vector3(center.x, center.y + 0.35f, 0f);
        SpriteRenderer sr = burst.AddComponent<SpriteRenderer>();
        sr.sprite = burstSpr;
        sr.color = new Color(1f, 1f, 1f, 0.95f);
        sr.sortingOrder = 11;
        burst.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
        StartCoroutine(FadeAndDestroy(sr, 0.38f));
    }

    private IEnumerator ScaleAndDestroy(GameObject go, float duration)
    {
        float t = 0f;
        Vector3 startScale = go.transform.localScale;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            if (go != null)
                go.transform.localScale = startScale * (1f + t / duration * 0.5f);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    // =========================================================================
    // SKILL NOTIFICATION BANNER
    // =========================================================================
    public void ShowSkillBanner(string text)
    {
        if (skillNotificationBanner != null)
        {
            skillNotificationBanner.text = string.Empty;
            skillNotificationBanner.gameObject.SetActive(false);
        }
    }

    // =========================================================================
    // PAUSE
    // =========================================================================
    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
    }

    // =========================================================================
    // AUDIO SFX (PROCEDURAL SYNTH)
    // =========================================================================
    private enum SFXType { Slash, Dash, DarkBind, ShadowBlitz, Ultimate, Hurt, Death }

    private void EnsureAudioSource()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    private void PlaySFX(SFXType type)
    {
        if (audioSource == null) return;
        int sampleRate = AudioSettings.outputSampleRate;
        int samples;
        float[] data;

        switch (type)
        {
            case SFXType.Slash:
                samples = sampleRate / 10;
                data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / samples;
                    data[i] = Mathf.Sin(2f * Mathf.PI * (800f - 400f * t) * i / sampleRate) * (1f - t) * 0.5f;
                }
                PlayClip(data, sampleRate);
                break;

            case SFXType.Dash:
                samples = sampleRate / 8;
                data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / samples;
                    data[i] = Mathf.Sin(2f * Mathf.PI * 300f * i / sampleRate) * (1f - t) * 0.4f
                             + Random.Range(-0.1f, 0.1f) * (1f - t);
                }
                PlayClip(data, sampleRate);
                break;

            case SFXType.DarkBind:
                samples = sampleRate / 5;
                data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / samples;
                    float env = t < 0.1f ? t / 0.1f : 1f - (t - 0.1f) / 0.9f;
                    data[i] = Mathf.Sin(2f * Mathf.PI * (150f + 50f * t) * i / sampleRate) * env * 0.5f;
                }
                PlayClip(data, sampleRate);
                break;

            case SFXType.ShadowBlitz:
                samples = sampleRate / 4;
                data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / samples;
                    data[i] = Mathf.Sin(2f * Mathf.PI * (240f + 520f * t) * i / sampleRate) * (1f - t * 0.65f) * 0.5f;
                }
                PlayClip(data, sampleRate);
                break;

            case SFXType.Ultimate:
                samples = sampleRate / 2;
                data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / samples;
                    float env = t < 0.05f ? t / 0.05f : Mathf.Pow(1f - t, 0.5f);
                    data[i] = (Mathf.Sin(2f * Mathf.PI * 60f * i / sampleRate) * 0.6f
                             + Random.Range(-0.1f, 0.1f) * 0.3f) * env;
                }
                PlayClip(data, sampleRate);
                break;

            case SFXType.Hurt:
                samples = sampleRate / 12;
                data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / samples;
                    data[i] = Random.Range(-1f, 1f) * (1f - t) * 0.4f;
                }
                PlayClip(data, sampleRate);
                break;

            case SFXType.Death:
                samples = sampleRate / 3;
                data = new float[samples];
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / samples;
                    data[i] = Mathf.Sin(2f * Mathf.PI * (400f - 350f * t) * i / sampleRate) * Mathf.Pow(1f - t, 1.5f) * 0.5f;
                }
                PlayClip(data, sampleRate);
                break;
        }
    }

    private void PlayClip(float[] data, int sampleRate)
    {
        AudioClip clip = AudioClip.Create("SFX", data.Length, 1, sampleRate, false);
        clip.SetData(data, 0);
        audioSource.PlayOneShot(clip, 0.7f);
    }

#if UNITY_EDITOR
    [ContextMenu("Auto Find Scene References")]
    public void AutoFindSceneReferences_Editor()
    {
        AutoFindSceneReferences();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
