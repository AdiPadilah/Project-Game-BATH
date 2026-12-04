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
///   Skill 3  : Shadow Blitz (12s) — Aura vanish -> Teleport backstab star-burst -> Return lightning slash explosion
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
    [Header("=== SKILL 1: SHADOW STEP — TRIPLE ZIG-ZAG (CD 5s) ===")]
    [SerializeField] private float skill1Cooldown = 5.0f;
    [SerializeField] private int skill1Damage = 45;
    [SerializeField] private float skill1DashSpeed = 24.0f;
    [SerializeField] private float skill1DashDuration = 0.21f;
    [SerializeField] private float skill1SlowDuration = 3.0f;
    [SerializeField] private float skill1PrepDuration = 0.06f;
    [SerializeField] private float skill1Dash2Duration = 0.21f;
    [SerializeField] private float skill1Dash3Duration = 0.23f;
    [SerializeField] private float skill1SkidDuration = 0.15f;
    [SerializeField] private float skill1DashDistance = 5.2f;
    [SerializeField] private float skill1HitRadius = 1.9f;

    [Header("=== SKILL 2: DARK BIND (CD 8s) ===")]
    [SerializeField] private float skill2Cooldown = 8.0f;
    [SerializeField] private int skill2ManaCost = 15;
    [SerializeField] private int skill2Damage = 75;
    [SerializeField] private float skill2Radius = 3.5f;
    [SerializeField] private float skill2RootDuration = 2.8f;

    [Header("=== SKILL 3: SHADOW BLITZ / SHADOW AMBUSH (CD 12s) ===")]
    [SerializeField] private float skill3Cooldown = 12.0f;
    [SerializeField] private int skill3ManaCost = 20;
    [SerializeField] private int skill3Pierce1Damage = 55;
    [SerializeField] private int skill3Pierce2Damage = 50;
    [SerializeField] private int skill3FinisherDamage = 150;
    [SerializeField] private float skill3AnticipationDuration = 0.22f;
    [SerializeField] private float skill3Dash1Duration = 0.20f;
    [SerializeField] private float skill3Dash2Duration = 0.18f;
    [SerializeField] private float skill3FinisherSlashDuration = 0.36f;
    [SerializeField] private float skill3FinisherBlastDuration = 0.46f;
    [SerializeField] private float skill3LandingDuration = 0.24f;
    [SerializeField] private float skill3SearchRange = 11.0f;
    [SerializeField] private float skill3PassThroughOffset = 2.2f;
    [SerializeField] private float skill3DashHitRadius = 2.2f;
    [SerializeField] private float skill3FinisherRadius = 5.5f;
    [SerializeField] private float skill3FinisherScale = 1.35f;
    [SerializeField] private float skill3FinisherHitStop = 0.07f;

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
    [SerializeField] private TextMeshProUGUI skillNotificationBanner;

    // =========================================================================
    // 5. INTERNAL STATE
    // =========================================================================
    private float skill1Timer = 0f;
    private float skill2Timer = 0f;
    private float skill3Timer = 0f;

    private int comboStep = 0;
    private float lastAttackTime = -10f;
    private float attackElapsed = 0f;
    private bool queuedAttack = false;
    private bool isAttacking = false;
    private bool isCastingSkill = false;
    private bool isDashing = false;
    private bool isJumpingPreview = false;
    private bool isWalking = false;
    private bool walkToggle = false;
    private bool isInvincible = false;
    private bool isDead = false;
    private Coroutine attackCoroutine;
    private Coroutine bannerCoroutine;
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
    private Sprite lightningTrailSprite;
    private Sprite starBurstSprite;
    private Sprite auraGlowSprite;
    private Sprite skillBtnFrameSprite;

    private AudioSource audioSource;

    // =========================================================================
    // LIFECYCLE
    // =========================================================================
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) { Destroy(gameObject); return; }

        if (Application.targetFrameRate < 60)
            Application.targetFrameRate = 60;

        EnsureAudioSource();
        EnsureProceduralSprites();
    }

    private void OnDisable()
    {
        if (!isPaused && Time.timeScale != 1f)
            Time.timeScale = 1f;
        if (playerSpriteRenderer != null)
            playerSpriteRenderer.enabled = true;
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

        TryFindImg(ref skill1CooldownOverlay,  "Overlay_ShadowStep");
        TryFindImg(ref skill2CooldownOverlay,  "Overlay_DarkBind");
        TryFindImg(ref skill3CooldownOverlay,  "Overlay_VoidSurge");

        TryFindTMP(ref skill1CooldownText,  "CD_ShadowStep");
        TryFindTMP(ref skill2CooldownText,  "CD_DarkBind");
        TryFindTMP(ref skill3CooldownText,  "CD_VoidSurge");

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
        if (btnSkill3  != null)
        {
            btnSkill3.interactable = true;
            btnSkill3.onClick.AddListener(PerformShadowBlitz);
            EnsureSkill3ButtonFrame();
        }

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

    private Sprite GetOrCreateSkillButtonFrameSprite()
    {
        if (skillBtnFrameSprite != null) return skillBtnFrameSprite;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = (size - 1) * 0.5f;
        float radius = 9f;
        float innerHalf = half - radius;
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float tY = (float)y / (size - 1);
            for (int x = 0; x < size; x++)
            {
                float qx = Mathf.Abs(x - half) - innerHalf;
                float qy = Mathf.Abs(y - half) - innerHalf;
                float outLen = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                float inDist = Mathf.Min(Mathf.Max(qx, qy), 0f);
                float dist = outLen + inDist - radius;

                if (dist > 0.6f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float aa = Mathf.Clamp01(0.6f - dist);
                Color col;
                if (dist >= -2.3f)
                {
                    // Outer neon void-violet border
                    float rimMix = Mathf.InverseLerp(-2.3f, 0f, dist);
                    col = Color.Lerp(new Color(0.56f, 0.28f, 0.96f, 0.96f), new Color(0.84f, 0.62f, 1f, 0.98f), rimMix);
                }
                else if (dist >= -4.2f)
                {
                    // Inner accent bevel
                    col = new Color(0.24f, 0.12f, 0.42f, 0.94f);
                }
                else
                {
                    // Dark obsidian-violet backing so bright starburst icon stands out clearly
                    col = new Color(
                        Mathf.Lerp(0.06f, 0.13f, tY),
                        Mathf.Lerp(0.03f, 0.06f, tY),
                        Mathf.Lerp(0.12f, 0.22f, tY),
                        0.92f);
                }

                col.a *= aa;
                pixels[y * size + x] = col;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        skillBtnFrameSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        return skillBtnFrameSprite;
    }

    private void EnsureSkill3ButtonFrame()
    {
        if (btnSkill3 == null) return;

        Image rootImg = btnSkill3.GetComponent<Image>();
        if (rootImg == null) return;

        Sprite frameSpr = GetOrCreateSkillButtonFrameSprite();
        Transform existingIcon = btnSkill3.transform.Find("Icon_Surge");

        if (existingIcon == null && rootImg.sprite != null && rootImg.sprite != frameSpr)
        {
            var iconGo = new GameObject("Icon_Surge", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(btnSkill3.transform, false);
            iconGo.transform.SetAsFirstSibling();

            var rt = iconGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(5f, 5f);
            rt.offsetMax = new Vector2(-5f, -5f);

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = rootImg.sprite;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;
        }

        rootImg.sprite = frameSpr;
        rootImg.type = Image.Type.Simple;
        rootImg.preserveAspect = false;
        rootImg.color = Color.white;
        rootImg.raycastTarget = true;

        var labelTr = btnSkill3.transform.Find("Label_Plate/Txt_Label");
        if (labelTr != null)
        {
            var labelTmp = labelTr.GetComponent<TextMeshProUGUI>();
            if (labelTmp != null) labelTmp.text = "3: Blitz [D/E]";
        }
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
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Alpha3))
            PerformShadowBlitz();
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

        attackCoroutine = StartCoroutine(AttackRoutine(dmg, DamageType.Physical, comboStep));
        PlaySFX(SFXType.Slash);
    }

    private void StopBasicAttackForSkill()
    {
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
        isAttacking = false;
        queuedAttack = false;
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

        attackCoroutine = null;
        isAttacking = false;
        if (queuedAttack && !isDead && !isDashing && !isCastingSkill)
            TriggerComboStep();
    }

    // =========================================================================
    // SKILL 1: SHADOW STEP (ULTRA-FAST TRIPLE ZIG-ZAG DASH COMBO)
    // =========================================================================
    public void PerformShadowStep()
    {
        if (isDead || isCastingSkill || isDashing) return;
        if (skill1Timer > 0f)
        {
            ShowSkillBanner($"Skill 1 Cooldown ({skill1Timer:F1}s)");
            return;
        }

        StopBasicAttackForSkill();
        skill1Timer = skill1Cooldown;
        PlaySFX(SFXType.Dash);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill1");

        Vector2 fallbackDir = new Vector2(facingDirection >= 0 ? 1f : -1f, 0f);
        if (moveInput.magnitude > 0.1f) fallbackDir = moveInput.normalized;

        StartCoroutine(ShadowStepRoutine(fallbackDir));
    }

    private IEnumerator ShadowStepRoutine(Vector2 fallbackDir)
    {
        isCastingSkill = true;
        isDashing = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 startPos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        DemonEnemy targetEnemy = FindNearestLivingEnemy(startPos, 9.5f);

        Vector2 dir1 = fallbackDir.sqrMagnitude > 0.01f ? fallbackDir.normalized : new Vector2(facingDirection >= 0 ? 1f : -1f, 0f);
        if (moveInput.magnitude <= 0.1f && targetEnemy != null)
        {
            Vector2 toEnemy = (Vector2)targetEnemy.transform.position - startPos;
            if (toEnemy.sqrMagnitude > 0.05f) dir1 = toEnemy.normalized;
        }

        float dirX = dir1.x >= 0f ? 1f : -1f;
        // If already hugging the destination wall, burst into the open arena across center
        float spaceAhead = dirX > 0f ? (6.8f - startPos.x) : (startPos.x + 6.8f);
        if (spaceAhead < 3.2f) dirX = -dirX;

        facingDirection = dirX >= 0f ? 1 : -1;
        if (playerSpriteRenderer != null) playerSpriteRenderer.flipX = (facingDirection < 0);

        Collider2D playerCol = playerObject != null ? playerObject.GetComponent<Collider2D>() : null;
        if (playerCol != null) playerCol.enabled = false;

        // Phase 0: Brief crouched dagger-ready stance (0.00..0.06s)
        SpawnLightningTrailVFX(startPos, new Vector2(dirX, 0f), false);
        yield return new WaitForSeconds(skill1PrepDuration);

        // Compute 3 long-range zig-zag waypoints inside arena bounds
        float sweepDist = Mathf.Max(4.2f, Mathf.Max(skill1DashDistance, skill1DashSpeed * skill1DashDuration));
        float enemyY = (targetEnemy != null && !targetEnemy.IsDead)
            ? Mathf.Clamp(targetEnemy.transform.position.y - startPos.y, -1.2f, 1.2f)
            : (startPos.y > 0.5f ? -0.45f : 0.45f);

        Vector2 p1 = ClampArenaPos(startPos + new Vector2(dirX * sweepDist, enemyY * 0.55f));
        Vector2 p2 = ClampArenaPos(p1 + new Vector2(-dirX * (sweepDist * 1.12f), enemyY >= 0f ? -0.55f : 0.55f));
        Vector2 p3 = ClampArenaPos(p2 + new Vector2(dirX * (sweepDist * 1.14f), (targetEnemy != null && !targetEnemy.IsDead)
            ? Mathf.Clamp(targetEnemy.transform.position.y - p2.y, -1.0f, 1.0f) * 0.55f
            : 0f));

        int dmgDash1 = Mathf.Max(15, Mathf.RoundToInt(skill1Damage * 0.55f));
        int dmgDash2 = Mathf.Max(18, Mathf.RoundToInt(skill1Damage * 0.65f));
        int dmgDash3 = Mathf.Max(25, skill1Damage);

        // Dash 1: Long-range dash with dark-purple shadow clones & crescent slash trail
        yield return StartCoroutine(ExecuteShadowStepDash(startPos, p1, skill1DashDuration, dmgDash1, false));

        // Sharp Pivot Burst + Dash 2: Super-fast opposite zig-zag dash with violent violet arcs
        facingDirection = -facingDirection;
        if (playerSpriteRenderer != null) playerSpriteRenderer.flipX = (facingDirection < 0);
        SpawnPurpleShockwaveRing(p1, 1.45f, 0.16f);
        PlaySFX(SFXType.Slash);
        yield return StartCoroutine(ExecuteShadowStepDash(p1, p2, skill1Dash2Duration, dmgDash2, false));

        // Snap Pivot Back + Dash 3: Final explosive long-range piercing dash + blinding cross-flare thrust
        facingDirection = -facingDirection;
        if (playerSpriteRenderer != null) playerSpriteRenderer.flipX = (facingDirection < 0);
        SpawnPurpleShockwaveRing(p2, 1.65f, 0.18f);
        PlaySFX(SFXType.Dash);
        yield return StartCoroutine(ExecuteShadowStepDash(p2, p3, skill1Dash3Duration, dmgDash3, true));

        // Phase 4: Skid smoothly to a halt in idle dagger-ready stance (frame 7: 0.71..0.86s)
        Vector2 skidEnd = ClampArenaPos(p3 + new Vector2(dirX * 0.55f, 0f));
        float skidElapsed = 0f;
        float skidGhost = 0f;
        while (skidElapsed < skill1SkidDuration)
        {
            skidElapsed += Time.deltaTime;
            float st = Mathf.Clamp01(skidElapsed / Mathf.Max(0.01f, skill1SkidDuration));
            float easeOut = 1f - Mathf.Pow(1f - st, 2f);
            if (playerObject != null)
            {
                Vector2 cur = Vector2.Lerp(p3, skidEnd, easeOut);
                playerObject.transform.position = new Vector3(cur.x, cur.y, 0f);
            }
            skidGhost += Time.deltaTime;
            if (skidGhost >= 0.045f)
            {
                skidGhost = 0f;
                SpawnAfterimage(new Color(0.28f, 0.05f, 0.65f, 0.42f));
            }
            yield return null;
        }
        if (playerObject != null)
            playerObject.transform.position = new Vector3(skidEnd.x, skidEnd.y, 0f);

        if (playerCol != null) playerCol.enabled = true;
        isInvincible = false;
        isDashing = false;
        isCastingSkill = false;
    }

    private IEnumerator ExecuteShadowStepDash(Vector2 fromPos, Vector2 toPos, float duration, int damage, bool finalCrossFlare)
    {
        HashSet<DemonEnemy> hitSet = new HashSet<DemonEnemy>();
        Vector2 dir = (toPos - fromPos).sqrMagnitude > 0.001f
            ? (toPos - fromPos).normalized
            : new Vector2(facingDirection >= 0 ? 1f : -1f, 0f);

        float elapsed = 0f;
        float ghostTimer = 0f;
        float arcTimer = 0f;
        bool crossFlareFired = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float t = 1f - Mathf.Pow(1f - rawT, 1.45f);
            Vector2 cur = Vector2.Lerp(fromPos, toPos, t);

            if (playerObject != null)
                playerObject.transform.position = new Vector3(cur.x, cur.y, 0f);

            ghostTimer += Time.deltaTime;
            if (ghostTimer >= 0.022f)
            {
                ghostTimer = 0f;
                Color shadowCol = finalCrossFlare
                    ? new Color(0.48f, 0.10f, 0.92f, 0.78f)
                    : new Color(0.24f, 0.03f, 0.56f, 0.82f);
                SpawnAfterimage(shadowCol);
            }

            arcTimer += Time.deltaTime;
            if (arcTimer >= 0.048f)
            {
                arcTimer = 0f;
                SpawnLightningTrailVFX(cur, dir);
                if (!finalCrossFlare)
                    SpawnVioletArcSlashVFX(cur, dir);
            }

            // Trigger blinding purple cross-flare thrust VFX cleanly on Dash 3 peak (0.58s+)
            if (finalCrossFlare && !crossFlareFired && rawT >= 0.54f)
            {
                crossFlareFired = true;
                PlaySFX(SFXType.Slash);
                CameraShake(0.24f, 0.14f);
                SpawnSkill1CrossFlareVFX(cur + dir * 1.05f, dir);
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(cur, skill1HitRadius);
            foreach (var c in hits)
            {
                var e = c.GetComponent<DemonEnemy>();
                if (e != null && !e.IsDead && hitSet.Add(e))
                {
                    e.TakeDamage(damage, DamageType.Physical, dir * (finalCrossFlare ? 1.8f : 0.9f));
                    e.ApplySlow(0.4f, skill1SlowDuration);
                    SpawnLightningTrailVFX(e.transform.position, dir);
                }
            }
            yield return null;
        }

        if (playerObject != null)
            playerObject.transform.position = new Vector3(toPos.x, toPos.y, 0f);
        if (!finalCrossFlare)
            SpawnCrescentVFX(toPos);
    }

    // =========================================================================
    // SKILL 2: DARK BIND
    // =========================================================================
    public void PerformDarkBind()
    {
        if (isDead || isCastingSkill || isDashing || skill2Timer > 0f) return;
        if (currentMana < skill2ManaCost)
        {
            ShowSkillBanner($"MP Kurang! Butuh {skill2ManaCost} MP");
            return;
        }

        StopBasicAttackForSkill();
        skill2Timer = skill2Cooldown;
        currentMana -= skill2ManaCost;
        PlaySFX(SFXType.DarkBind);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill2");

        StartCoroutine(DarkBindRoutine());
    }

    private IEnumerator DarkBindRoutine()
    {
        isCastingSkill = true;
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
        isCastingSkill = false;
    }

    // =========================================================================
    // SKILL 3: SHADOW BLITZ & MUTILATION (4-PHASE DASH + FINISHER)
    // =========================================================================
    public void PerformShadowBlitz()
    {
        if (isDead || isCastingSkill || isDashing) return;
        if (skill3Timer > 0f)
        {
            ShowSkillBanner($"Skill 3 Cooldown ({skill3Timer:F1}s)");
            return;
        }
        if (currentMana < skill3ManaCost)
        {
            ShowSkillBanner($"MP Kurang! Butuh {skill3ManaCost} MP");
            return;
        }

        StopBasicAttackForSkill();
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

    private Vector2 ClampArenaPos(Vector2 p)
    {
        return new Vector2(Mathf.Clamp(p.x, -6.8f, 6.8f), Mathf.Clamp(p.y, -3.5f, 3.0f));
    }

    private IEnumerator ShadowBlitzRoutine(Vector2 fallbackDir)
    {
        isCastingSkill = true;
        isAttacking = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 startPos = ClampArenaPos(playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero);
        DemonEnemy targetEnemy = FindNearestLivingEnemy(startPos, skill3SearchRange);

        Vector2 forwardDir = fallbackDir.sqrMagnitude > 0.01f ? fallbackDir.normalized : new Vector2(facingDirection >= 0 ? 1f : -1f, 0f);
        if (targetEnemy != null)
        {
            Vector2 toEnemy = (Vector2)targetEnemy.transform.position - startPos;
            if (toEnemy.sqrMagnitude > 0.01f) forwardDir = toEnemy.normalized;
        }
        if (Mathf.Abs(forwardDir.x) < 0.35f)
            forwardDir = new Vector2(facingDirection >= 0 ? 1f : -1f, forwardDir.y * 0.45f).normalized;

        facingDirection = forwardDir.x >= 0f ? 1 : -1;
        if (playerSpriteRenderer != null) playerSpriteRenderer.flipX = (facingDirection < 0);

        Collider2D playerCol = playerObject != null ? playerObject.GetComponent<Collider2D>() : null;
        if (playerCol != null) playerCol.enabled = false;

        // -----------------------------------------------------------------
        // FASE 1 (0.00..0.22s): Dark Purple Aura -> Vanish Into Shadow Smoke
        // -----------------------------------------------------------------
        SpriteRenderer dimSr = SpawnSkill3DimOverlay(0.72f);
        SpawnPurpleAuraFreezeVFX(startPos, skill3AnticipationDuration + 0.12f);

        float preVanish = Mathf.Max(0.06f, skill3AnticipationDuration * 0.68f);
        yield return new WaitForSeconds(preVanish);

        SpawnPurpleShadowSmokeVFX(startPos, 1.35f);
        SpawnAfterimage(new Color(0.24f, 0.03f, 0.52f, 0.85f));
        if (playerSpriteRenderer != null) playerSpriteRenderer.enabled = false;

        yield return new WaitForSeconds(Mathf.Max(0.03f, skill3AnticipationDuration - preVanish));

        // -----------------------------------------------------------------
        // FASE 2 (0.22..0.48s): Teleport Behind Enemy -> Rapid Piercing Thrust -> Star-Burst Impact
        // -----------------------------------------------------------------
        Vector2 enemyAnchor = (targetEnemy != null && !targetEnemy.IsDead)
            ? (Vector2)targetEnemy.transform.position
            : ClampArenaPos(startPos + forwardDir * 3.4f);

        float behindOffset = Mathf.Max(1.6f, skill3PassThroughOffset);
        Vector2 behindPos = ClampArenaPos(enemyAnchor + forwardDir * behindOffset);
        if (Vector2.Distance(behindPos, enemyAnchor) < 1.15f)
            behindPos = ClampArenaPos(enemyAnchor - forwardDir * behindOffset);

        Vector2 backstabDir = (enemyAnchor - behindPos).sqrMagnitude > 0.02f
            ? (enemyAnchor - behindPos).normalized
            : -forwardDir;

        if (playerObject != null)
            playerObject.transform.position = new Vector3(behindPos.x, behindPos.y, 0f);
        if (Mathf.Abs(backstabDir.x) > 0.05f)
            facingDirection = backstabDir.x >= 0f ? 1 : -1;
        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.flipX = (facingDirection < 0);
            playerSpriteRenderer.enabled = true;
        }
        SpawnPurpleShadowSmokeVFX(behindPos, 1.25f);
        PlaySFX(SFXType.Dash);

        Vector2 thrustEnd = ClampArenaPos(enemyAnchor + backstabDir * 0.85f);
        yield return StartCoroutine(ExecutePierceDash(
            behindPos, thrustEnd, skill3Dash1Duration, skill3Pierce1Damage,
            0.18f, backstabDir, false));

        // Sharp Violet Star-Burst Impact right on connect
        Vector2 impactPoint = (targetEnemy != null && !targetEnemy.IsDead)
            ? Vector2.Lerp(thrustEnd, (Vector2)targetEnemy.transform.position, 0.65f)
            : thrustEnd + backstabDir * 0.55f;

        SpawnCrossFlareBurst("VFX_Skill3BackstabStar", impactPoint, backstabDir, 2.35f, 3.2f, 0.24f, true,
            Mathf.Atan2(backstabDir.y, backstabDir.x) * Mathf.Rad2Deg, 90f);
        SpawnPurpleShockwaveRing(impactPoint, 2.0f, 0.20f);
        ApplyRadiusPierceDamage(impactPoint, skill3DashHitRadius + 0.5f, skill3Pierce2Damage, backstabDir * 1.4f);
        CameraShake(0.32f, 0.16f);
        PlaySFX(SFXType.Slash);

        Time.timeScale = 0.14f;
        yield return new WaitForSecondsRealtime(0.045f);
        Time.timeScale = 1f;

        float impactHold = Mathf.Max(0.05f, skill3Dash2Duration * 0.62f);
        yield return new WaitForSeconds(impactHold);

        // -----------------------------------------------------------------
        // FASE 3 (0.54..0.96s): Teleport Back to Origin -> Dark Purple Lightning Blade Charge
        // -----------------------------------------------------------------
        SpawnPurpleShadowSmokeVFX(thrustEnd, 1.25f);
        if (playerSpriteRenderer != null) playerSpriteRenderer.enabled = false;

        float warpReturnTime = Mathf.Max(0.04f, skill3Dash2Duration - impactHold);
        yield return new WaitForSeconds(warpReturnTime);

        if (playerObject != null)
            playerObject.transform.position = new Vector3(startPos.x, startPos.y, 0f);

        Vector2 originFaceDir = (targetEnemy != null && !targetEnemy.IsDead)
            ? ((Vector2)targetEnemy.transform.position - startPos).normalized
            : forwardDir;
        if (originFaceDir.sqrMagnitude < 0.01f) originFaceDir = forwardDir;
        facingDirection = originFaceDir.x >= 0f ? 1 : -1;
        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.flipX = (facingDirection < 0);
            playerSpriteRenderer.enabled = true;
        }
        SpawnPurpleShadowSmokeVFX(startPos, 1.30f);

        if (dimSr != null)
            dimSr.color = new Color(0.02f, 0.0f, 0.06f, 0.84f);

        PlaySFX(SFXType.DarkBind);
        StartCoroutine(SpawnBladeLightningChargeVFX(startPos, skill3FinisherSlashDuration));
        yield return new WaitForSeconds(skill3FinisherSlashDuration);

        // -----------------------------------------------------------------
        // FASE 4 (0.96..1.42s): Massive Screen-Filling Purple Energy Slash Explosion
        // -----------------------------------------------------------------
        float swingTime = Mathf.Max(0.10f, skill3FinisherBlastDuration * 0.35f);
        Vector2 swingEnd = ClampArenaPos(startPos + originFaceDir * 0.85f);
        PlaySFX(SFXType.Slash);
        SpawnUpwardCrescentSlashVFX(startPos);

        float swElapsed = 0f;
        while (swElapsed < swingTime)
        {
            swElapsed += Time.deltaTime;
            float st = Mathf.Clamp01(swElapsed / swingTime);
            if (playerObject != null)
            {
                Vector2 p = Vector2.Lerp(startPos, swingEnd, 1f - Mathf.Pow(1f - st, 2f));
                playerObject.transform.position = new Vector3(p.x, p.y, 0f);
            }
            yield return null;
        }

        if (playerObject != null)
            playerObject.transform.localScale = Vector3.one * skill3FinisherScale;

        Vector2 explosionCenter = ClampArenaPos(swingEnd + new Vector2(facingDirection * 2.1f, 0.3f));
        if (targetEnemy != null && !targetEnemy.IsDead)
            explosionCenter = Vector2.Lerp(explosionCenter, (Vector2)targetEnemy.transform.position, 0.50f);

        SpawnScreenFillingPurpleExplosionVFX(explosionCenter, originFaceDir);
        ApplyFinisherDamage(explosionCenter, skill3FinisherRadius, skill3FinisherDamage);
        CameraShake(0.58f, 0.44f);
        PlaySFX(SFXType.Ultimate);

        if (skill3FinisherHitStop > 0.005f)
        {
            Time.timeScale = 0.08f;
            yield return new WaitForSecondsRealtime(skill3FinisherHitStop);
            Time.timeScale = 1f;
        }

        yield return new WaitForSeconds(Mathf.Max(0.08f, skill3FinisherBlastDuration - swingTime));

        // -----------------------------------------------------------------
        // FASE 5 (1.42..1.66s): Low Crouched Landing Pose & Settle
        // -----------------------------------------------------------------
        if (dimSr != null)
            StartCoroutine(FadeAndDestroy(dimSr, skill3LandingDuration, true));

        Vector2 settleStart = playerObject != null ? (Vector2)playerObject.transform.position : swingEnd;
        Vector2 settleEnd = ClampArenaPos(settleStart + new Vector2(facingDirection * 0.38f, 0f));
        Vector3 startScale = playerObject != null ? playerObject.transform.localScale : Vector3.one;
        float settleElapsed = 0f;
        while (settleElapsed < skill3LandingDuration)
        {
            settleElapsed += Time.deltaTime;
            float st = Mathf.Clamp01(settleElapsed / Mathf.Max(0.01f, skill3LandingDuration));
            float easeOut = 1f - (1f - st) * (1f - st);
            if (playerObject != null)
            {
                Vector2 p = Vector2.Lerp(settleStart, settleEnd, easeOut);
                playerObject.transform.position = new Vector3(p.x, p.y, 0f);
                playerObject.transform.localScale = Vector3.Lerp(startScale, Vector3.one, easeOut);
            }
            yield return null;
        }

        if (playerCol != null) playerCol.enabled = true;
        if (playerObject != null) playerObject.transform.localScale = Vector3.one;
        if (playerSpriteRenderer != null) playerSpriteRenderer.enabled = true;
        Time.timeScale = 1f;
        isInvincible = false;
        isAttacking = false;
        isCastingSkill = false;
    }

    private void ApplyRadiusPierceDamage(Vector2 center, float radius, int damage, Vector2 knockback)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (var c in hits)
        {
            var e = c.GetComponent<DemonEnemy>();
            if (e != null && !e.IsDead)
            {
                e.TakeDamage(damage, DamageType.Physical, knockback);
                SpawnLightningTrailVFX(e.transform.position, knockback.sqrMagnitude > 0.01f ? knockback : Vector2.right, true);
            }
        }
    }

    private IEnumerator ExecutePierceDash(Vector2 fromPos, Vector2 toPos, float duration, int damage, float shakeMag, Vector2 moveDir, bool spawnSlashArcs)
    {
        HashSet<DemonEnemy> hitSet = new HashSet<DemonEnemy>();
        float elapsed = 0f;
        float ghostTimer = 0f;
        float boltTimer = 0f;
        bool triggeredShake = false;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            // Dash 1: explosive acceleration launch; Dash 2 (chained): maintains high kinetic speed cleanly
            float t = spawnSlashArcs
                ? Mathf.Lerp(rawT, 1f - Mathf.Pow(1f - rawT, 1.35f), 0.5f)
                : 1f - Mathf.Pow(1f - rawT, 1.65f);

            Vector2 cur = Vector2.Lerp(fromPos, toPos, t);

            if (playerObject != null)
                playerObject.transform.position = new Vector3(cur.x, cur.y, 0f);

            ghostTimer += Time.deltaTime;
            if (ghostTimer >= 0.028f)
            {
                ghostTimer = 0f;
                SpawnAfterimage(spawnSlashArcs ? new Color(0.58f, 0.14f, 1f, 0.72f) : new Color(0.28f, 0.04f, 0.65f, 0.78f));
            }

            boltTimer += Time.deltaTime;
            if (boltTimer >= 0.038f)
            {
                boltTimer = 0f;
                SpawnLightningTrailVFX(cur, moveDir);
                if (spawnSlashArcs)
                    SpawnVioletArcSlashVFX(cur, moveDir);
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(cur, skill3DashHitRadius);
            foreach (var c in hits)
            {
                var e = c.GetComponent<DemonEnemy>();
                if (e != null && !e.IsDead && hitSet.Add(e))
                {
                    e.TakeDamage(damage, DamageType.Physical, moveDir.normalized * 1.35f);
                    SpawnLightningTrailVFX(e.transform.position, moveDir);
                    if (!triggeredShake)
                    {
                        triggeredShake = true;
                        CameraShake(shakeMag, 0.12f);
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
        if (btnSkill3 != null) btnSkill3.interactable = true;
        SetCDOverlay(skill1CooldownOverlay,   skill1CooldownText,   0f, skill1Cooldown);
        SetCDOverlay(skill2CooldownOverlay,   skill2CooldownText,   0f, skill2Cooldown);
        SetCDOverlay(skill3CooldownOverlay,   skill3CooldownText,   0f, skill3Cooldown);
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

        SetCDOverlay(skill1CooldownOverlay,   skill1CooldownText,   skill1Timer,   skill1Cooldown);
        SetCDOverlay(skill2CooldownOverlay,   skill2CooldownText,   skill2Timer,   skill2Cooldown);
        SetCDOverlay(skill3CooldownOverlay,   skill3CooldownText,   skill3Timer,   skill3Cooldown);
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
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float nx = (x - 63.5f) / 63.5f;
                float ny = (y - 63.5f) / 63.5f;
                float r = Mathf.Clamp01(Mathf.Sqrt(nx * nx * 0.85f + ny * ny));
                // Heavy shadow vignette: keeps spotlight readable center (~0.32 dark tint) and crushes outer corners into deep obsidian-purple (~0.96)
                float a = Mathf.Clamp01(0.32f + Mathf.Pow(r, 1.45f) * 0.68f);
                tex.SetPixel(x, y, new Color(0.02f, 0.005f, 0.06f, a));
            }
            tex.Apply();
            dimVignetteSprite = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128f);
        }

        if (lightningTrailSprite == null)
        {
            var tex = new Texture2D(96, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 96; x++)
            {
                float u = x / 95f;
                float ny = (y - 15.5f) / 15.5f;
                float zig = 0.28f * Mathf.Sin(u * 19f) + 0.14f * Mathf.Cos(u * 37f);
                float dist = Mathf.Abs(ny - zig);
                float taper = Mathf.Sin(u * Mathf.PI);
                float core = Mathf.Exp(-Mathf.Pow(dist / 0.14f, 2f)) * taper;
                float glow = Mathf.Exp(-Mathf.Pow(dist / 0.42f, 2f)) * taper;
                Color col = Color.Lerp(new Color(0.55f, 0.12f, 1f, glow * 0.85f), new Color(1f, 0.92f, 1f, Mathf.Clamp01(core * 1.1f)), core);
                col.a = Mathf.Clamp01(core + glow * 0.72f);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            lightningTrailSprite = Sprite.Create(tex, new Rect(0, 0, 96, 32), new Vector2(0.5f, 0.5f), 48f);
        }

        if (starBurstSprite == null)
        {
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float nx = (x - 63.5f) / 63.5f;
                float ny = (y - 63.5f) / 63.5f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ang = Mathf.Atan2(ny, nx);
                // 8-point radiant star rays + diagonal cross-slash spikes
                float spikes = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 6f);
                float diag = Mathf.Pow(Mathf.Abs(Mathf.Cos((ang - 0.7854f) * 2f)), 10f);
                float core = Mathf.Exp(-Mathf.Pow(r / 0.22f, 2f));
                float ray = Mathf.Clamp01((1f - r) * (0.4f + 0.85f * spikes + diag));
                float a = Mathf.Clamp01(core + ray * 0.85f);
                Color col = Color.Lerp(new Color(0.58f, 0.12f, 1f, a), new Color(1f, 0.94f, 1f, a), Mathf.Clamp01(core * 1.2f + diag * 0.5f * (1f - r)));
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            starBurstSprite = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 64f);
        }

        if (auraGlowSprite == null)
        {
            var tex = new Texture2D(96, 96, TextureFormat.RGBA32, false);
            for (int y = 0; y < 96; y++)
            for (int x = 0; x < 96; x++)
            {
                float nx = (x - 47.5f) / 47.5f;
                float ny = (y - 47.5f) / 47.5f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ang = Mathf.Atan2(ny, nx);
                float ring = Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.12f, 2f)) * (0.6f + 0.4f * Mathf.Sin(ang * 6f));
                float inner = Mathf.Exp(-Mathf.Pow(r / 0.55f, 2f)) * 0.65f;
                float a = Mathf.Clamp01(ring + inner);
                tex.SetPixel(x, y, Color.Lerp(new Color(0.5f, 0.08f, 0.98f, a), new Color(0.92f, 0.75f, 1f, a), ring * 0.6f));
            }
            tex.Apply();
            auraGlowSprite = Sprite.Create(tex, new Rect(0, 0, 96, 96), new Vector2(0.5f, 0.5f), 64f);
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
        SpawnAfterimage(new Color(0.4f, 0.1f, 0.9f, 0.6f));
    }

    private void SpawnAfterimage(Color tint)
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
        sr.color = tint;
        StartCoroutine(FadeAndDestroy(sr, 0.28f));
    }

    private IEnumerator FadeAndDestroy(SpriteRenderer sr, float duration, bool unscaled = false)
    {
        float t = 0f;
        Color start = sr.color;
        while (t < duration)
        {
            t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            if (sr != null) sr.color = Color.Lerp(start, new Color(start.r, start.g, start.b, 0f), Mathf.Clamp01(t / Mathf.Max(0.001f, duration)));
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
        // Scale 128px-at-128PPU (1 unit) vignette across wide viewport so edges are heavily shadowed while center highlights character
        dimObj.transform.localScale = new Vector3(24f, 15f, 1f);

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

    private void SpawnPurpleAuraFreezeVFX(Vector2 pos, float duration)
    {
        Sprite aurSpr = auraGlowSprite != null ? auraGlowSprite : runicCircleSprite;
        if (aurSpr != null)
        {
            GameObject aura = new GameObject("VFX_Skill3PurpleAura");
            aura.transform.position = new Vector3(pos.x, pos.y + 0.65f, 0f);
            SpriteRenderer sr = aura.AddComponent<SpriteRenderer>();
            sr.sprite = aurSpr;
            sr.color = new Color(0.82f, 0.36f, 1f, 0.92f);
            sr.sortingOrder = 7;
            aura.transform.localScale = Vector3.one * 0.7f;
            StartCoroutine(PulseAndDestroyAura(aura, sr, duration + 0.06f));
        }

        for (int i = 0; i < 3; i++)
        {
            SpawnLightningTrailVFX(pos + Random.insideUnitCircle * 0.35f, new Vector2(Mathf.Cos(i * 2.1f), Mathf.Sin(i * 2.1f)), true);
        }
    }

    private IEnumerator PulseAndDestroyAura(GameObject go, SpriteRenderer sr, float duration)
    {
        float t = 0f;
        while (t < duration && go != null && sr != null)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float pulse = 1.0f + 1.35f * p + 0.15f * Mathf.Sin(t * 36f);
            go.transform.localScale = Vector3.one * pulse;
            go.transform.Rotate(0f, 0f, 140f * Time.unscaledDeltaTime);
            Color c = sr.color;
            c.a = Mathf.Lerp(0.92f, 0f, Mathf.Pow(p, 1.5f));
            sr.color = c;
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void SpawnPurpleShockwaveRing(Vector2 pos, float endScale, float duration)
    {
        Sprite ringSpr = auraGlowSprite != null ? auraGlowSprite : voidGateSprite;
        if (ringSpr == null) return;
        GameObject ring = new GameObject("VFX_Skill3Shockwave");
        ring.transform.position = new Vector3(pos.x, pos.y + 0.55f, 0f);
        ring.transform.localScale = Vector3.one * 0.55f;
        SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
        sr.sprite = ringSpr;
        sr.color = new Color(0.92f, 0.58f, 1f, 0.95f);
        sr.sortingOrder = 11;
        StartCoroutine(ScaleAndDestroy(ring, duration));
        StartCoroutine(FadeAndDestroy(sr, duration, true));
    }

    private void SpawnLightningTrailVFX(Vector2 pos, Vector2 moveDir, bool unscaled = false)
    {
        if (lightningTrailSprite == null) return;
        GameObject bolt = new GameObject("VFX_Skill3Lightning");
        bolt.transform.position = new Vector3(pos.x, pos.y + Random.Range(0.2f, 0.95f), 0f);
        float ang = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg + Random.Range(-18f, 18f);
        bolt.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        bolt.transform.localScale = new Vector3(Random.Range(1.25f, 2.0f), Random.Range(0.85f, 1.35f), 1f);

        SpriteRenderer sr = bolt.AddComponent<SpriteRenderer>();
        sr.sprite = lightningTrailSprite;
        sr.color = new Color(0.88f, 0.55f, 1f, 0.92f);
        sr.sortingOrder = 11;
        StartCoroutine(FadeAndDestroy(sr, 0.16f, unscaled));
    }

    private void SpawnVioletArcSlashVFX(Vector2 pos, Vector2 moveDir)
    {
        if (crescentSprite == null) return;
        GameObject arc = new GameObject("VFX_Skill3VioletArc");
        arc.transform.position = new Vector3(pos.x, pos.y + 0.55f, 0f);
        float baseAng = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
        arc.transform.rotation = Quaternion.Euler(0f, 0f, baseAng + Random.Range(-55f, 55f));
        arc.transform.localScale = new Vector3(1.55f, 1.55f, 1f);

        SpriteRenderer sr = arc.AddComponent<SpriteRenderer>();
        sr.sprite = crescentSprite;
        sr.color = new Color(0.82f, 0.30f, 1f, 0.90f);
        sr.sortingOrder = 11;
        StartCoroutine(FadeAndDestroy(sr, 0.18f));
    }

    private void SpawnUpwardCrescentSlashVFX(Vector2 origin)
    {
        if (crescentSprite == null) return;
        GameObject slash = new GameObject("VFX_Skill3UpwardCrescent");
        slash.transform.position = new Vector3(origin.x + facingDirection * 1.1f, origin.y + 0.85f, 0f);
        slash.transform.rotation = Quaternion.Euler(0f, 0f, facingDirection > 0 ? 52f : 128f);
        slash.transform.localScale = new Vector3(facingDirection * 2.1f, 2.1f, 1f);
        SpriteRenderer sr = slash.AddComponent<SpriteRenderer>();
        sr.sprite = crescentSprite;
        sr.color = new Color(0.95f, 0.72f, 1f, 0.96f);
        sr.sortingOrder = 12;
        StartCoroutine(ScaleAndDestroy(slash, 0.24f));
        StartCoroutine(FadeAndDestroy(sr, 0.24f));
    }

    private void SpawnPurpleShadowSmokeVFX(Vector2 pos, float scale = 1.25f)
    {
        for (int i = 0; i < 4; i++)
        {
            Sprite spr = (i % 2 == 0 && shadowSprite != null) ? shadowSprite : auraGlowSprite;
            if (spr == null) continue;
            GameObject smoke = new GameObject("VFX_ShadowSmoke");
            Vector2 jitter = new Vector2(Random.Range(-0.42f, 0.42f), Random.Range(0.05f, 0.85f));
            smoke.transform.position = new Vector3(pos.x + jitter.x, pos.y + jitter.y, 0f);
            smoke.transform.localScale = Vector3.one * (scale * Random.Range(0.75f, 1.35f));
            SpriteRenderer sr = smoke.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = i % 2 == 0
                ? new Color(0.16f, 0.02f, 0.34f, 0.90f)
                : new Color(0.62f, 0.20f, 0.98f, 0.72f);
            sr.sortingOrder = 10;
            StartCoroutine(ScaleAndDestroy(smoke, 0.28f));
            StartCoroutine(FadeAndDestroy(sr, 0.28f, true));
        }
    }

    private IEnumerator SpawnBladeLightningChargeVFX(Vector2 origin, float duration)
    {
        SpawnPurpleShockwaveRing(origin, 1.55f, duration * 0.7f);
        float t = 0f;
        float boltCd = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            boltCd -= Time.deltaTime;
            if (boltCd <= 0f)
            {
                boltCd = 0.055f;
                Vector2 bladePos = (playerObject != null ? (Vector2)playerObject.transform.position : origin)
                                   + new Vector2(-facingDirection * 0.28f, 0.58f);
                Vector2 arcDir = Random.insideUnitCircle.normalized;
                if (arcDir.sqrMagnitude < 0.01f) arcDir = Vector2.up;
                SpawnLightningTrailVFX(bladePos + arcDir * 0.25f, arcDir, false);
            }
            yield return null;
        }
    }

    private void SpawnScreenFillingPurpleExplosionVFX(Vector2 center, Vector2 dir)
    {
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        SpawnCrossFlareBurst("VFX_Skill3ScreenExplosion", center, dir, 4.8f, 6.2f, 0.42f, true,
            ang, ang + 90f, 34f, -34f);

        SpawnPurpleShockwaveRing(center, 5.4f, 0.38f);

        if (crescentSprite != null)
        {
            foreach (float slashTilt in new float[] { 28f, -24f })
            {
                GameObject wave = new GameObject("VFX_Skill3ScreenSlash");
                wave.transform.position = new Vector3(center.x, center.y + 0.45f, 0f);
                wave.transform.rotation = Quaternion.Euler(0f, 0f, slashTilt);
                wave.transform.localScale = new Vector3(facingDirection * 4.4f, 4.4f, 1f);
                SpriteRenderer sr = wave.AddComponent<SpriteRenderer>();
                sr.sprite = crescentSprite;
                sr.color = new Color(0.95f, 0.72f, 1f, 0.96f);
                sr.sortingOrder = 13;
                StartCoroutine(ScaleAndDestroy(wave, 0.34f));
                StartCoroutine(FadeAndDestroy(sr, 0.34f, true));
            }
        }
    }

    private void SpawnCrossFlareBurst(string tag, Vector2 center, Vector2 dir, float starScale, float beamScale,
                                      float duration, bool unscaled, params float[] beamAngles)
    {
        if (starBurstSprite != null)
        {
            GameObject flare = new GameObject(tag);
            flare.transform.position = new Vector3(center.x, center.y + 0.45f, 0f);
            flare.transform.localScale = Vector3.one * starScale;
            SpriteRenderer sr = flare.AddComponent<SpriteRenderer>();
            sr.sprite = starBurstSprite;
            sr.color = new Color(0.98f, 0.86f, 1f, 0.98f);
            sr.sortingOrder = 13;
            StartCoroutine(ScaleAndDestroy(flare, duration));
            StartCoroutine(FadeAndDestroy(sr, duration, unscaled));
        }

        if (lightningTrailSprite != null && beamAngles != null)
        {
            foreach (float ang in beamAngles)
            {
                GameObject beam = new GameObject(tag + "_Beam");
                beam.transform.position = new Vector3(center.x, center.y + 0.45f, 0f);
                beam.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                beam.transform.localScale = new Vector3(beamScale, 1.35f, 1f);
                SpriteRenderer bsr = beam.AddComponent<SpriteRenderer>();
                bsr.sprite = lightningTrailSprite;
                bsr.color = new Color(1f, 0.94f, 1f, 0.98f);
                bsr.sortingOrder = 13;
                StartCoroutine(FadeAndDestroy(bsr, duration * 0.9f, unscaled));
            }
        }
    }

    private void SpawnSkill1CrossFlareVFX(Vector2 center, Vector2 dir)
    {
        float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        SpawnCrossFlareBurst("VFX_Skill1CrossFlare", center, dir, 2.25f, 3.0f, 0.24f, false, baseAng, 90f);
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
        if (skillNotificationBanner == null) return;

        if (bannerCoroutine != null)
        {
            StopCoroutine(bannerCoroutine);
            bannerCoroutine = null;
        }

        if (string.IsNullOrEmpty(text))
        {
            skillNotificationBanner.text = string.Empty;
            skillNotificationBanner.gameObject.SetActive(false);
            return;
        }

        skillNotificationBanner.text = text;
        skillNotificationBanner.raycastTarget = false;
        skillNotificationBanner.gameObject.SetActive(true);
        bannerCoroutine = StartCoroutine(HideSkillBannerAfterDelay(0.95f));
    }

    private IEnumerator HideSkillBannerAfterDelay(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (skillNotificationBanner != null)
        {
            skillNotificationBanner.text = string.Empty;
            skillNotificationBanner.gameObject.SetActive(false);
        }
        bannerCoroutine = null;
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
