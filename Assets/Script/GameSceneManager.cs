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

    [Header("=== AUTO XP & LEVELING (500 XP / LEVEL) ===")]
    [SerializeField] private int currentXp = 0;
    [SerializeField] private int xpPerLevel = 500;
    [SerializeField] private int xpPerSkeletonKill = 100;
    [SerializeField] private int xpPerGuardKill = 150;
    [SerializeField] private int xpPerBossKill = 500;
    [SerializeField] private int hpPerLevelGain = 20;
    [SerializeField] private int mpPerLevelGain = 10;

    [Header("=== MOVEMENT PHYSICS & JUICE ===")]
    [SerializeField] private float moveAcceleration = 13.5f;
    [SerializeField] private float moveDeceleration = 11.5f;
    [SerializeField] private float turnaroundAcceleration = 22.0f;
    [SerializeField] [Range(0.2f, 0.8f)] private float walkSpeedMultiplier = 0.45f;
    [SerializeField] private float maxLeanAngle = 7.5f;
    [SerializeField] private float strideBobScaleY = 0.055f;
    [SerializeField] private float strideBobScaleX = 0.032f;
    [SerializeField] private float squashSpringRate = 16.0f;
    [SerializeField] private float dustBurstCooldown = 0.14f;

    [Header("=== 2.5D JUMP & OBSTACLE TRAVERSAL ===")]
    [SerializeField] private float jumpLaunchVelocity = 6.2f;
    [SerializeField] private float jumpGravityUp = 28.0f;
    [SerializeField] private float jumpGravityDown = 34.0f;
    [SerializeField] private float jumpShortHopCutoffVel = 2.8f;
    [SerializeField] private float airMoveSpeedMultiplier = 1.08f;
    [SerializeField] private float jumpAnticipationDuration = 0.028f;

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
    [Header("=== BASIC ATTACK: VOID SLASH (4-DIR LONG SWORD) ===")]
    [SerializeField] private int voidSlashDmg1 = 25;
    [SerializeField] private int voidSlashDmg2 = 35;
    [SerializeField] private int voidSlashDmg3 = 65;
    [SerializeField] private float attackRange = 3.4f;
    [SerializeField] private float longSwordForwardOffset = 1.85f;
    [SerializeField] private float longSwordWidth = 2.0f;
    [SerializeField] private Transform playerAttackPoint;
    [SerializeField] private float comboResetTime = 0.85f;

    [Header("=== SKILL 1: SHADOW STEP (CD 5s) ===")]
    [Header("=== SKILL 1: SHADOW STEP — TRIPLE ZIG-ZAG (CD 5s) ===")]
    [SerializeField] private float skill1Cooldown = 5.0f;
    [SerializeField] private int skill1Damage = 45;
    [SerializeField] private float skill1DashSpeed = 28.0f;
    [SerializeField] private float skill1DashDuration = 0.11f;
    [SerializeField] private float skill1SlowDuration = 3.0f;
    [SerializeField] private float skill1PrepDuration = 0.04f;
    [SerializeField] private float skill1Dash2Duration = 0.11f;
    [SerializeField] private float skill1Dash3Duration = 0.13f;
    [SerializeField] private float skill1SkidDuration = 0.09f;
    [SerializeField] private float skill1DashDistance = 5.2f;
    [SerializeField] private float skill1HitRadius = 1.9f;
    [SerializeField] private float skill1SearchRange = 10.5f;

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

    [Header("=== MAP & CAMERA BOUNDS ===")]
    [SerializeField] private float mapMinX = -51.0f;
    [SerializeField] private float mapMaxX =  35.0f;
    [SerializeField] private float mapMinY = -12.0f;
    [SerializeField] private float mapMaxY =  12.0f;
    [SerializeField] private float arenaMinX = -47.8f;
    [SerializeField] private float arenaMaxX =  32.8f;
    [SerializeField] private float arenaMinY = -10.8f;
    [SerializeField] private float arenaMaxY =  10.5f;

    [Header("=== HUD ===")]
    [SerializeField] private Image portraitImage;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private Slider mpSlider;
    [SerializeField] private TextMeshProUGUI mpText;
    [SerializeField] private Slider xpSlider;
    [SerializeField] private TextMeshProUGUI xpText;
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
    private bool isJumpingPreview => !isGrounded || isAnticipatingJump;
    private bool isWalking = false;

    // 2.5D Jump & variable-height obstacle traversal state
    private bool isGrounded = true;
    private bool isAnticipatingJump = false;
    private float jumpAnticipationTimer = 0f;
    private float jumpHeight = 0f;
    private float groundElevation = 0f;
    private float jumpVerticalVel = 0f;
    private float jumpPeakHeight = 0f;
    private float coyoteTimer = 0f;
    private float jumpBufferTimer = 0f;
    private float jumpHoldMinTimer = 0f;
    private float landAnimTimer = 0f;
    private bool fallAudioPlayed = false;
    private Transform jumpBodyVisualTransform;
    private SpriteRenderer jumpBodyVisualRenderer;
    private SpriteRenderer shadowSpriteRenderer;
    private Color shadowBaseColor = new Color(0f, 0f, 0f, 0.85f);
    private BoxCollider2D playerBoxCollider;
    private Collider2D supportingObstacleCol;
    private int supportingObstacleSortOrder = -300;
    private int highestPassedObstacleOrder = int.MinValue;
    private float detectedSupportHeight = 0f;
    private Collider2D detectedSupportCol;
    private int detectedSupportSortOrder = -300;
    private Vector2 pendingSlideVelocity = Vector2.zero;
    private readonly List<Collider2D> ignoredJumpColliders = new List<Collider2D>(16);
    private readonly HashSet<Collider2D> ignoredJumpColliderSet = new HashSet<Collider2D>();
    private readonly HashSet<Collider2D> frameNearbyObstacles = new HashSet<Collider2D>();
    private readonly Collider2D[] nearbyObstacleHits = new Collider2D[48];
    private bool walkToggle = false;
    private bool isInvincible = false;
    private bool isDead = false;
    private Coroutine attackCoroutine;
    private Coroutine bannerCoroutine;
    private bool isPaused = false;
    private bool isCutsceneActive = false;
    private float cutsceneSpeedMultiplier = 0.85f;
    private bool cutsceneSuspendProceduralVisuals = false;
    private Vector2? cutsceneCameraFocus = null;
    private float? cutsceneCameraOrthoSize = null;
    public bool IsCutsceneActive => isCutsceneActive;

    // Progresi Cerita: mencegah Aether langsung OP di awal (buka bertahap per tahap cerita)
    private bool isBasicAttackUnlocked = true;
    private bool isSkill1Unlocked = true;
    private bool isSkill2Unlocked = true;
    private bool isSkill3Unlocked = true;
    public bool IsBasicAttackUnlocked => isBasicAttackUnlocked;
    public bool IsSkill1Unlocked => isSkill1Unlocked;
    public bool IsSkill2Unlocked => isSkill2Unlocked;
    public bool IsSkill3Unlocked => isSkill3Unlocked;

    private Vector2 moveInput;
    private Vector2 smoothVelocity;
    private int facingDirection = 1;
    private Vector2 lastMoveDir = Vector2.down;
    private Vector2 aimDirection = Vector2.right;
    private Vector2 lastDiagonalAim = Vector2.zero;
    private float lastDiagonalTime = -10f;

    // Procedural locomotion & juice state
    private float animVelocitySmooth = 0f;
    private Vector2 animMoveDirSmooth = Vector2.down;
    private LocomotionJuiceState juiceState;
    private Transform playerShadowTransform;
    private Vector3 shadowBaseLocalScale = new Vector3(0.85f, 0.30f, 1f);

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
    private Sprite resonanceCrystalSprite;
    private TMP_Text resonanceStatusText;
    private GameObject levelUpToastRoot;
    private TMP_Text levelUpToastText;
    private Coroutine levelUpToastCoroutine;

    [Header("=== AUDIO & BGM (PLAYER PACK) ===")]
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.45f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.90f;
    [Range(0f, 1f)] [SerializeField] private float footstepVolume = 0.72f;

    private AudioSource audioSource;
    private AudioSource stepAudioSource;
    private AudioSource skillAudioSource;
    private AudioSource bgmAudioSource;

    private AudioClip clipBgmLoop;
    private AudioClip[] walkStepClips;
    private AudioClip[] runStepClips;
    private AudioClip clipJump;
    private AudioClip clipFall;
    private AudioClip clipLand;
    private AudioClip clipLandHard;
    private AudioClip clipDash;
    private AudioClip clipAttack1;
    private AudioClip clipAttack2;
    private AudioClip clipAttack3;
    private AudioClip clipAttackHit;
    private AudioClip clipSkillNeon;
    private AudioClip clipSkillShadowDash;
    private AudioClip clipSkillVoid;
    private AudioClip clipSkillEnergy;

    private int lastWalkStepIdx = -1;
    private int lastRunStepIdx = -1;

    private RectTransform minimapRect;
    private RectTransform minimapDotRect;
    public int PlayerSortOrder => playerSpriteRenderer != null ? playerSpriteRenderer.sortingOrder : 0;

    // =========================================================================
    // LIFECYCLE
    // =========================================================================
    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) { Destroy(gameObject); return; }

        if (Application.targetFrameRate < 60)
            Application.targetFrameRate = 60;

        JumpableObstacle.ClearCache();
        EnsureAudioSource();
        LoadPlayerAudioClips();
        EnsureProceduralSprites();
    }

    private void OnDisable()
    {
        if (!isPaused && Time.timeScale != 1f)
            Time.timeScale = 1f;
        CleanupJumpState();
        if (playerSpriteRenderer != null)
            playerSpriteRenderer.enabled = true;
        ResetProceduralLocomotionVisuals(true);
        if (bgmAudioSource != null)
            bgmAudioSource.Stop();
        if (skillAudioSource != null)
            skillAudioSource.Stop();
    }

    private void Start()
    {
        AutoFindSceneReferences();
        InitializeMapBoundsFromGround();
        InitHUD();
        ShowSkillBanner(string.Empty);
        var testAnimPanel = GameObject.Find("TestAnim_Panel");
        if (testAnimPanel != null) testAnimPanel.SetActive(false);
        UpdateHUDValues();
        SpawnInitialEnemies();
        StartBackgroundMusic();
    }

    private void Update()
    {
        if (isDead || isPaused) return;

        if (!isCutsceneActive)
            HandleInput();

        UpdateJumpPhysics(Time.deltaTime);
        UpdateCooldowns();
        RegenerateMana();
        UpdateCameraFollow();
        UpdateHUDValues();
        UpdatePlayerAnimation();
        UpdateFootsteps();
    }

    private void FixedUpdate()
    {
        if (isDead) return;
        if (!isCutsceneActive)
            UpdateObstacleCollisionsAndSupport();
        if (isDashing || isAttacking) return;
        HandleMovement();
    }

    private void LateUpdate()
    {
        if (isDead || isPaused) return;
        ApplyProceduralLocomotionVisuals();
        SyncJumpBodyAndShadowVisuals();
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
            if (playerBoxCollider == null)
                playerBoxCollider = playerObject.GetComponent<BoxCollider2D>();

            if (playerShadowTransform == null)
            {
                playerShadowTransform = playerObject.transform.Find("Shadow");
                if (playerShadowTransform != null)
                {
                    shadowBaseLocalScale = playerShadowTransform.localScale;
                    shadowSpriteRenderer = playerShadowTransform.GetComponent<SpriteRenderer>();
                    if (shadowSpriteRenderer != null)
                        shadowBaseColor = shadowSpriteRenderer.color;
                }
            }
            EnsureJumpBodyVisual();

            if (playerAttackPoint == null)
            {
                playerAttackPoint = playerObject.transform.Find("AttackPoint");
                if (playerAttackPoint == null)
                {
                    var apGo = new GameObject("AttackPoint");
                    apGo.transform.SetParent(playerObject.transform, false);
                    playerAttackPoint = apGo.transform;
                }
                Vector2 dir = GetCardinalAttackDirection();
                LocomotionJuiceUtility.ComputeLongSwordAttackFrame(
                    playerObject.transform.position, dir, longSwordForwardOffset, attackRange, longSwordWidth, false,
                    out Vector2 center, out _, out float ang);
                LocomotionJuiceUtility.UpdateAttackPointTransform(playerAttackPoint, center, ang);
            }
        }

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (enemyContainer == null)
        {
            var ec = GameObject.Find("EnemyContainer");
            if (ec != null) enemyContainer = ec.transform;
        }

        // HUD auto-find
        TryFind(ref portraitImage,          "Portrait_Aether");
        TryFind(ref portraitImage,          "Img_Portrait");
        TryFind(ref levelText,              "Txt_Level");
        TryFind(ref nameText,               "Txt_Name");
        TryFind(ref hpSlider,               "Slider_HP");
        TryFind(ref hpText,                 "Txt_HP");
        TryFind(ref mpSlider,               "Slider_MP");
        TryFind(ref mpText,                 "Txt_MP");
        TryFind(ref xpSlider,               "Slider_XP");
        TryFindTMP(ref xpText,              "Txt_XP");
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

        // Resonance stars (scene uses Star_1..Star_5; fallback Star_0..Star_4)
        for (int i = 0; i < resonanceStarImages.Length; i++)
        {
            if (resonanceStarImages[i] != null) continue;
            var go = GameObject.Find($"Star_{i + 1}") ?? GameObject.Find($"Star_{i}");
            if (go != null)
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
                if (shSr != null)
                {
                    if (shSr.sprite == null) shSr.sprite = shadowSprite;
                    shSr.sortingOrder = -300;
                    shadowSpriteRenderer = shSr;
                    shadowBaseColor = shSr.color;
                }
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

    private bool IsInFreeLocomotion =>
        !isDead && !isPaused && !isAttacking && !isDashing && !isCastingSkill && !isJumpingPreview;

    // =========================================================================
    // ANIMATION DRIVER
    // =========================================================================
    private void UpdatePlayerAnimation()
    {
        if (playerAnimator == null) return;

        float speedNorm = moveSpeed > 0.01f ? Mathf.Clamp01(smoothVelocity.magnitude / moveSpeed) : 0f;
        float blendRate = 1f - Mathf.Exp(-18f * Time.deltaTime);
        animVelocitySmooth = Mathf.Lerp(animVelocitySmooth, speedNorm, blendRate);
        if (animVelocitySmooth < 0.015f && moveInput.sqrMagnitude < 0.01f)
            animVelocitySmooth = 0f;

        // Cegah vektor berlawanan 180 derajat terkunci selamanya oleh Lerp+Normalize
        // (misal saat berbalik dari hadap kamera (0,-1) menjadi jalan ke atas (0,+1))
        if (lastMoveDir.sqrMagnitude > 0.001f)
        {
            if (isCutsceneActive || animMoveDirSmooth.sqrMagnitude < 0.01f || Vector2.Dot(animMoveDirSmooth, lastMoveDir) < 0.25f)
            {
                animMoveDirSmooth = lastMoveDir;
            }
            else
            {
                animMoveDirSmooth = Vector2.Lerp(animMoveDirSmooth, lastMoveDir, blendRate);
                if (animMoveDirSmooth.sqrMagnitude > 0.0001f)
                    animMoveDirSmooth.Normalize();
            }
        }

        if (!isGrounded || isAnticipatingJump)
        {
            playerAnimator.SetBool("isGrounded", false);
            if (!isAttacking && !isDashing)
            {
                Vector2 dir4 = LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDirection);
                float yNorm = isAnticipatingJump ? 1f : (jumpVerticalVel > 0.6f ? 1f : Mathf.Clamp(jumpVerticalVel / 2.2f, -1f, 1f));
                playerAnimator.SetFloat("yVelocity", yNorm);
                playerAnimator.SetFloat("xVelocity", animVelocitySmooth);
                playerAnimator.SetFloat("moveX", dir4.x);
                playerAnimator.SetFloat("moveY", dir4.y);
                playerAnimator.speed = jumpVerticalVel > 0f ? 2.15f : 1.15f;
            }
        }
        else
        {
            playerAnimator.SetBool("isGrounded", true);
            if (!isAttacking && !isDashing)
            {
                Vector2 animDir = (landAnimTimer > 0f || isCutsceneActive)
                    ? LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDirection)
                    : animMoveDirSmooth;
                playerAnimator.SetFloat("xVelocity", animVelocitySmooth);
                playerAnimator.SetFloat("yVelocity", 0f);
                playerAnimator.SetFloat("moveX", animDir.x);
                playerAnimator.SetFloat("moveY", animDir.y);
            }

            // Sinkronkan kecepatan playback clip dengan kecepatan lari / transisi landing agar responsif
            if (landAnimTimer > 0f)
            {
                playerAnimator.speed = moveInput.sqrMagnitude > 0.01f ? 1.65f : 1.25f;
            }
            else if (IsInFreeLocomotion && animVelocitySmooth > 0.06f)
            {
                bool inWalkBand = animVelocitySmooth < 0.60f;
                float minWalkSpeedRatio = isCutsceneActive ? 0.72f : 0.78f;
                float speedRatio = inWalkBand
                    ? Mathf.Clamp(animVelocitySmooth / Mathf.Max(0.1f, walkSpeedMultiplier), minWalkSpeedRatio, 1.08f)
                    : Mathf.Clamp(0.76f + animVelocitySmooth * 0.34f, 0.85f, 1.12f);
                playerAnimator.speed = speedRatio;
            }
            else
            {
                playerAnimator.speed = 1f;
            }
        }

        // Atur flipX sprite (4 arah saat Idle, Walk, Run, Attack, maupun Jump/Fall/Land):
        // - Saat menghadap Atas atau Bawah, jangan mirror (flipX = false)
        //   agar animasi 4-arah (Up/Down) tampil sesuai arah gerak.
        // - Saat menghadap Kiri/Kanan atau Dash, mirror sesuai facing.
        if (playerSpriteRenderer != null)
        {
            Vector2 resolvedFacing = LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDirection);
            bool usingVerticalSprite = !isDashing && Mathf.Abs(resolvedFacing.y) > 0.5f;
            if (usingVerticalSprite)
                playerSpriteRenderer.flipX = false;
            else if (!isDashing && Mathf.Abs(resolvedFacing.x) > 0.5f)
                playerSpriteRenderer.flipX = (resolvedFacing.x < 0f);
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

    // =========================================================================
    // 8-DIRECTIONAL AIMING SYSTEM (ARAH INPUT GERAKAN 8-ARAH)
    // =========================================================================
    private void UpdateAimFromInput(float h, float v)
    {
        bool hasH = Mathf.Abs(h) > 0.1f;
        bool hasV = Mathf.Abs(v) > 0.1f;

        if (hasH && hasV)
        {
            aimDirection = new Vector2(h, v).normalized;
            lastDiagonalAim = aimDirection;
            lastDiagonalTime = Time.time;
        }
        else if (hasH || hasV)
        {
            // Beri jeda singkat saat melepas salah satu tombol diagonal agar bidikan serong tidak langsung batal
            if (Time.time - lastDiagonalTime > 0.09f)
                aimDirection = new Vector2(h, v).normalized;
            else
                aimDirection = lastDiagonalAim;
        }
        // Jika diam (tidak ada input gerakan), pertahankan aimDirection 8-arah terakhir
    }

    public Vector2 GetAimDirection()
    {
        if (aimDirection.sqrMagnitude > 0.001f)
            return aimDirection.normalized;
        if (lastMoveDir.sqrMagnitude > 0.001f)
            return lastMoveDir.normalized;
        return new Vector2(facingDirection >= 0 ? 1f : -1f, 0f);
    }

    public Vector2 GetCardinalAttackDirection()
    {
        float h = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float v = (Input.GetKey(KeyCode.UpArrow)    ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        if (Mathf.Abs(h) > 0.1f || Mathf.Abs(v) > 0.1f)
            return LocomotionJuiceUtility.SnapToCardinal4(new Vector2(h, v), lastMoveDir, facingDirection);
        return LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDirection);
    }

    private Vector2 GetAimTargetPosition(float defaultDistance)
    {
        Vector2 startPos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        return ClampArenaPos(startPos + GetAimDirection() * defaultDistance);
    }

    private void SetFacingFromDirection(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.0001f) return;
        Vector2 n = dir.normalized;
        if (Mathf.Abs(n.x) > 0.05f)
            facingDirection = n.x >= 0f ? 1 : -1;
        UpdateCardinalFacing(n.x, n.y);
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

        UpdateAimFromInput(h, v);

        if (!isAttacking && !isDashing && !isCastingSkill)
        {
            if (moveInput.sqrMagnitude > 0.01f)
            {
                if (h > 0.1f) facingDirection = 1;
                else if (h < -0.1f) facingDirection = -1;

                UpdateCardinalFacing(h, v);
            }
        }

        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (Input.GetKeyDown(KeyCode.Z))
            TriggerJumpInput(false);
        if (Input.GetKeyUp(KeyCode.Z))
            HandleJumpKeyReleased();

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
        else if (Input.GetKeyDown(KeyCode.H))
            PerformTakeHitPreview();
        else if (Input.GetKeyDown(KeyCode.R))
            ResetPreviewResources();
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            TogglePause();
    }

    // =========================================================================
    // MOVEMENT & PROCEDURAL JUICE
    // =========================================================================
    private void HandleMovement()
    {
        if (playerRigidbody == null) return;

        if (isCutsceneActive)
        {
            float csSpeed = moveInput.sqrMagnitude > 0.001f ? moveSpeed * Mathf.Max(0f, cutsceneSpeedMultiplier) : 0f;
            float csAccel = moveAcceleration * 0.68f;
            float csDecel = moveDeceleration * 0.75f;
            smoothVelocity = LocomotionJuiceUtility.StepSmoothVelocity(
                smoothVelocity,
                moveInput,
                csSpeed,
                csAccel,
                csDecel,
                turnaroundAcceleration,
                Time.fixedDeltaTime);
            playerRigidbody.velocity = smoothVelocity;
            return;
        }

        float activeSpeed = (isWalking || walkToggle) ? moveSpeed * walkSpeedMultiplier : moveSpeed;
        if (!isGrounded)
            activeSpeed *= airMoveSpeedMultiplier;
        smoothVelocity = LocomotionJuiceUtility.StepSmoothVelocity(
            smoothVelocity,
            moveInput,
            activeSpeed,
            moveAcceleration,
            moveDeceleration,
            turnaroundAcceleration,
            Time.fixedDeltaTime);

        playerRigidbody.velocity = smoothVelocity + pendingSlideVelocity;
    }

    private void ResetProceduralLocomotionVisuals(bool resetAnimatorSpeed)
    {
        if (resetAnimatorSpeed && playerAnimator != null)
            playerAnimator.speed = 1f;

        juiceState.ResetVisuals();

        if (playerObject != null)
        {
            playerObject.transform.localScale = Vector3.one;
            playerObject.transform.localRotation = Quaternion.identity;
        }

        if (playerShadowTransform != null)
        {
            playerShadowTransform.rotation = Quaternion.identity;
            playerShadowTransform.localScale = shadowBaseLocalScale;
        }
    }

    private void ApplyProceduralLocomotionVisuals()
    {
        if (cutsceneSuspendProceduralVisuals || playerObject == null) return;

        if (!IsInFreeLocomotion)
        {
            if (playerAnimator != null && isGrounded && !isAnticipatingJump && landAnimTimer <= 0f)
                playerAnimator.speed = 1f;
            if (!isGrounded || isAnticipatingJump)
            {
                playerObject.transform.localScale = Vector3.one;
                playerObject.transform.localRotation = Quaternion.identity;
            }
            if (juiceState.active && isDead)
                ResetProceduralLocomotionVisuals(true);
            juiceState.active = false;
            return;
        }

        LocomotionJuiceUtility.EvaluateTransformJuice(
            ref juiceState,
            smoothVelocity,
            moveSpeed,
            maxLeanAngle,
            strideBobScaleX,
            strideBobScaleY,
            squashSpringRate,
            Time.deltaTime,
            out float scaleX,
            out float scaleY,
            out float leanDeg,
            out float strideLift,
            out float bobBlend);

        playerObject.transform.localScale = new Vector3(scaleX, scaleY, 1f);
        playerObject.transform.localRotation = Quaternion.Euler(0f, 0f, leanDeg);

        // Pastikan bayangan kaki tetap rata horizontal saat berada di permukaan tanah normal
        if (playerShadowTransform != null && isGrounded && !isAnticipatingJump && groundElevation <= 0.004f)
        {
            playerShadowTransform.rotation = Quaternion.identity;
            playerShadowTransform.localPosition = new Vector3(0f, -0.05f, 0f);
            float liftShrink = 1f - strideLift * 0.09f * bobBlend;
            playerShadowTransform.localScale = new Vector3(
                (shadowBaseLocalScale.x * liftShrink) / Mathf.Max(0.5f, scaleX),
                (shadowBaseLocalScale.y * liftShrink) / Mathf.Max(0.5f, scaleY),
                shadowBaseLocalScale.z);
        }
    }

    // =========================================================================
    // ANIMATION SHOWCASE HELPERS (Walk / Jump / Fall / Land / Combo / Hit)
    // =========================================================================
    public void PerformFullComboPreview()
    {
        if (isDead || isCutsceneActive || isAttacking || isDashing || !isBasicAttackUnlocked) return;
        ResetProceduralLocomotionVisuals(true);
        Vector2 previewDir = GetCardinalAttackDirection();
        SetFacingFromDirection(previewDir);
        animMoveDirSmooth = previewDir;
        if (playerAnimator != null)
        {
            playerAnimator.SetFloat("moveX", previewDir.x);
            playerAnimator.SetFloat("moveY", previewDir.y);
            playerAnimator.SetTrigger("attackCombo");
        }
        if (playerSpriteRenderer != null)
            playerSpriteRenderer.flipX = (Mathf.Abs(previewDir.y) <= 0.5f && previewDir.x < 0f);
        StartCoroutine(FullComboPreviewRoutine());
    }

    private IEnumerator FullComboPreviewRoutine()
    {
        isAttacking = true;
        queuedAttack = false;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 previewDir = GetCardinalAttackDirection();
        SetFacingFromDirection(previewDir);
        if (clipSkillNeon != null)
            PlaySkillClip(clipSkillNeon, 0.92f, 0f);
        yield return new WaitForSeconds(0.18f);
        if (clipSkillNeon == null) PlayCombatAttackClip(1);
        Vector2 pos1 = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        LocomotionJuiceUtility.ComputeLongSwordAttackFrame(
            pos1, previewDir, longSwordForwardOffset, attackRange, longSwordWidth, false,
            out Vector2 hitPos1, out _, out float ang1);
        LocomotionJuiceUtility.UpdateAttackPointTransform(playerAttackPoint, hitPos1, ang1);
        LocomotionJuiceUtility.SpawnLongSwordSlashVFX(
            this, crescentSprite, pos1, previewDir, 1, longSwordForwardOffset, attackRange, PlayerSortOrder);

        yield return new WaitForSeconds(0.24f);
        PlayCombatAttackClip(3);
        Vector2 pos3 = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        LocomotionJuiceUtility.ComputeLongSwordAttackFrame(
            pos3, previewDir, longSwordForwardOffset, attackRange, longSwordWidth, true,
            out Vector2 hitPos3, out _, out float ang3);
        LocomotionJuiceUtility.UpdateAttackPointTransform(playerAttackPoint, hitPos3, ang3);
        LocomotionJuiceUtility.SpawnLongSwordSlashVFX(
            this, crescentSprite, pos3, previewDir, 3, longSwordForwardOffset, attackRange, PlayerSortOrder);

        yield return new WaitForSeconds(0.36f);
        isAttacking = false;
    }

    public void PerformJumpPreview()
    {
        TriggerJumpInput(true);
    }

    /// <summary>Buffers a 2.5D jump request (tap Z = short low hop, hold Z = higher leap).</summary>
    public void TriggerJumpInput(bool fromButton)
    {
        if (isDead || isPaused) return;
        jumpBufferTimer = 0.14f;
        if (fromButton)
            jumpHoldMinTimer = 0.28f;
        TryStartJumpFromBuffer();
    }

    /// <summary>Cuts upward velocity when Z is released early for responsive short hops over low objects.</summary>
    public void HandleJumpKeyReleased()
    {
        if (jumpHoldMinTimer <= 0f && !isGrounded && !isAnticipatingJump && jumpVerticalVel > jumpShortHopCutoffVel)
            jumpVerticalVel = jumpShortHopCutoffVel;
    }

    private void TryStartJumpFromBuffer()
    {
        if (jumpBufferTimer <= 0f) return;
        if (isDead || isPaused || isDashing || isCastingSkill || isAttacking || isAnticipatingJump) return;
        if (!isGrounded && coyoteTimer <= 0f) return;

        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        isAnticipatingJump = true;
        jumpAnticipationTimer = Mathf.Max(0.01f, jumpAnticipationDuration);
        fallAudioPlayed = false;

        if (moveInput.sqrMagnitude > 0.01f)
        {
            Vector2 boost = moveInput.normalized * Mathf.Max(smoothVelocity.magnitude, moveSpeed * 1.06f);
            smoothVelocity = boost;
            if (playerRigidbody != null) playerRigidbody.velocity = smoothVelocity;
        }

        PlayStepClip(clipJump, 0.85f, 1f);
        if (playerObject != null)
        {
            int fxOrder = Mathf.Max(PlayerSortOrder, supportingObstacleSortOrder + 6);
            PlayerJumpUtility.SpawnJumpImpactFX(this, playerObject.transform.position, groundElevation, 0.50f, fxOrder, false);
        }
    }

    private void UpdateJumpPhysics(float dt)
    {
        if (jumpBufferTimer > 0f) jumpBufferTimer -= dt;
        if (coyoteTimer > 0f) coyoteTimer -= dt;
        if (jumpHoldMinTimer > 0f) jumpHoldMinTimer -= dt;
        if (landAnimTimer > 0f) landAnimTimer -= dt;

        if (isAnticipatingJump)
        {
            jumpAnticipationTimer -= dt;
            if (jumpAnticipationTimer <= 0f)
            {
                isAnticipatingJump = false;
                isGrounded = false;
                jumpHeight = groundElevation;
                groundElevation = 0f;
                supportingObstacleCol = null;
                supportingObstacleSortOrder = -300;
                jumpPeakHeight = jumpHeight;

                bool keepHigh = Input.GetKey(KeyCode.Z) || jumpHoldMinTimer > 0f;
                jumpVerticalVel = keepHigh
                    ? jumpLaunchVelocity
                    : Mathf.Max(jumpShortHopCutoffVel + 1.4f, jumpLaunchVelocity * 0.62f);
                UpdateObstacleCollisionsAndSupport();
            }
            return;
        }

        if (!isGrounded)
        {
            if (!Input.GetKey(KeyCode.Z) && jumpHoldMinTimer <= 0f && jumpVerticalVel > jumpShortHopCutoffVel)
                jumpVerticalVel = jumpShortHopCutoffVel;

            float grav = jumpVerticalVel > 0f ? jumpGravityUp : jumpGravityDown;
            jumpVerticalVel -= grav * dt;
            jumpHeight += jumpVerticalVel * dt;
            if (jumpHeight > jumpPeakHeight)
                jumpPeakHeight = jumpHeight;

            if (jumpVerticalVel <= 0f && !fallAudioPlayed)
            {
                fallAudioPlayed = true;
                PlayStepClip(clipFall, 0.68f, 1f);
            }

            if (jumpVerticalVel <= 0f)
            {
                float landingSurface = detectedSupportCol != null ? detectedSupportHeight : 0f;
                if (jumpHeight <= landingSurface)
                {
                    float dropDist = Mathf.Max(0f, jumpPeakHeight - landingSurface);
                    jumpHeight = landingSurface;
                    groundElevation = landingSurface;
                    supportingObstacleCol = detectedSupportCol;
                    supportingObstacleSortOrder = detectedSupportCol != null ? detectedSupportSortOrder : -300;
                    jumpVerticalVel = 0f;
                    isGrounded = true;
                    landAnimTimer = 0.16f;

                    float strength = Mathf.Clamp(dropDist / 0.55f, 0.35f, 1.0f);
                    juiceState.AddSquash(0.08f * strength, -0.08f * strength);

                    if (stepAudioSource != null) stepAudioSource.Stop();
                    AudioClip lClip = (dropDist > 0.72f && clipLandHard != null) ? clipLandHard : clipLand;
                    PlayStepClip(lClip, Mathf.Lerp(0.68f, 0.90f, strength), 1f);

                    if (dropDist > 0.70f)
                        CameraShake(0.022f, 0.06f);

                    if (playerObject != null)
                    {
                        int fxOrder = Mathf.Max(PlayerSortOrder, supportingObstacleSortOrder + 6);
                        PlayerJumpUtility.SpawnJumpImpactFX(this, playerObject.transform.position, landingSurface, strength, fxOrder, true);
                    }
                }
            }
        }
        else if (jumpBufferTimer > 0f)
        {
            TryStartJumpFromBuffer();
        }
    }

    private void UpdateObstacleCollisionsAndSupport()
    {
        if (playerBoxCollider == null) return;

        detectedSupportCol = null;
        detectedSupportHeight = 0f;
        detectedSupportSortOrder = -300;
        highestPassedObstacleOrder = int.MinValue;
        frameNearbyObstacles.Clear();

        Bounds pBounds = playerBoxCollider.bounds;
        int count = Physics2D.OverlapCircleNonAlloc(pBounds.center, 2.8f, nearbyObstacleHits);
        float effectiveHeight = Mathf.Max(jumpHeight, groundElevation);
        Vector2 slideAccum = Vector2.zero;

        for (int i = 0; i < count; i++)
        {
            Collider2D col = nearbyObstacleHits[i];
            if (col == null || col == playerBoxCollider || col.isTrigger || !col.enabled || !col.gameObject.activeInHierarchy)
                continue;

            frameNearbyObstacles.Add(col);
            JumpableObstacle.ResolveObstacle(col, out float obsHeight, out bool standable, out bool slideOutOnOverlap, out int obsOrder);

            bool overlapping = PlayerJumpUtility.CheckBoundsOverlap2D(pBounds, col.bounds, 0.01f);
            bool clearsTop = effectiveHeight >= (obsHeight - 0.06f);
            bool alreadyIgnored = ignoredJumpColliderSet.Contains(col);

            if (clearsTop || (alreadyIgnored && overlapping))
            {
                SetColliderIgnored(col, true);
                if (overlapping && obsOrder > highestPassedObstacleOrder)
                    highestPassedObstacleOrder = obsOrder;

                // If Aether landed while overlapping a solid non-standable prop (crate/grave/chest/enemy),
                // smoothly slide him off to the nearest edge instead of leaving him sunken inside the object.
                if (isGrounded && !isAnticipatingJump && !standable && slideOutOnOverlap && overlapping && alreadyIgnored)
                {
                    Bounds ob = col.bounds;
                    float ovX = Mathf.Min(pBounds.max.x, ob.max.x) - Mathf.Max(pBounds.min.x, ob.min.x);
                    float ovY = Mathf.Min(pBounds.max.y, ob.max.y) - Mathf.Max(pBounds.min.y, ob.min.y);
                    if (ovX > 0f && ovY > 0f)
                    {
                        if (ovX < ovY)
                            slideAccum.x += (pBounds.center.x >= ob.center.x ? 1f : -1f) * Mathf.Min(ovX + 0.02f, 6.0f * Time.fixedDeltaTime);
                        else
                            slideAccum.y += (pBounds.center.y >= ob.center.y ? 1f : -1f) * Mathf.Min(ovY + 0.02f, 6.0f * Time.fixedDeltaTime);
                    }
                }
            }
            else
            {
                SetColliderIgnored(col, false);
            }

            if (standable && obsHeight > 0.05f && obsHeight < JumpableObstacle.UnjumpableHeight * 0.5f && overlapping)
            {
                if (effectiveHeight >= obsHeight - 0.12f && obsHeight > detectedSupportHeight)
                {
                    detectedSupportHeight = obsHeight;
                    detectedSupportCol = col;
                    detectedSupportSortOrder = obsOrder;
                }
            }
        }

        if (slideAccum.sqrMagnitude > 0.00001f)
            pendingSlideVelocity = Vector2.ClampMagnitude(slideAccum / Mathf.Max(0.001f, Time.fixedDeltaTime), 5.5f);
        else
            pendingSlideVelocity = Vector2.zero;

        // Restore any previously ignored obstacles that went out of range or became inactive
        for (int i = ignoredJumpColliders.Count - 1; i >= 0; i--)
        {
            Collider2D col = ignoredJumpColliders[i];
            if (col == null || !col.gameObject.activeInHierarchy || !frameNearbyObstacles.Contains(col))
            {
                if (col != null)
                    Physics2D.IgnoreCollision(playerBoxCollider, col, false);
                ignoredJumpColliderSet.Remove(col);
                ignoredJumpColliders.RemoveAt(i);
            }
        }

        // Keep grounded state synced to elevated object tops & trigger fall when stepping off an edge
        if (isGrounded && !isAnticipatingJump)
        {
            if (detectedSupportCol != null)
            {
                groundElevation = detectedSupportHeight;
                jumpHeight = detectedSupportHeight;
                supportingObstacleCol = detectedSupportCol;
                supportingObstacleSortOrder = detectedSupportSortOrder;
            }
            else if (groundElevation > 0.01f)
            {
                groundElevation = 0f;
                supportingObstacleCol = null;
                supportingObstacleSortOrder = -300;
                isGrounded = false;
                coyoteTimer = 0.10f;
                jumpVerticalVel = -0.8f;
                jumpPeakHeight = jumpHeight;
                fallAudioPlayed = false;
            }
        }
    }

    private void SetColliderIgnored(Collider2D col, bool ignore)
    {
        if (col == null || playerBoxCollider == null) return;
        bool currentlyIgnored = ignoredJumpColliderSet.Contains(col);
        if (ignore && !currentlyIgnored)
        {
            Physics2D.IgnoreCollision(playerBoxCollider, col, true);
            ignoredJumpColliderSet.Add(col);
            ignoredJumpColliders.Add(col);
        }
        else if (!ignore && currentlyIgnored)
        {
            Physics2D.IgnoreCollision(playerBoxCollider, col, false);
            ignoredJumpColliderSet.Remove(col);
            ignoredJumpColliders.Remove(col);
        }
    }

    private void RestoreAllIgnoredJumpColliders()
    {
        if (playerBoxCollider != null)
        {
            for (int i = ignoredJumpColliders.Count - 1; i >= 0; i--)
            {
                Collider2D col = ignoredJumpColliders[i];
                if (col != null)
                    Physics2D.IgnoreCollision(playerBoxCollider, col, false);
            }
        }
        ignoredJumpColliders.Clear();
        ignoredJumpColliderSet.Clear();
        frameNearbyObstacles.Clear();
    }

    private void EnsureJumpBodyVisual()
    {
        if (playerObject == null || jumpBodyVisualTransform != null) return;

        Transform existing = playerObject.transform.Find("JumpBodyVisual");
        GameObject go = existing != null ? existing.gameObject : new GameObject("JumpBodyVisual");
        if (existing == null)
            go.transform.SetParent(playerObject.transform, false);

        jumpBodyVisualTransform = go.transform;
        jumpBodyVisualRenderer = go.GetComponent<SpriteRenderer>();
        if (jumpBodyVisualRenderer == null)
            jumpBodyVisualRenderer = go.AddComponent<SpriteRenderer>();
        jumpBodyVisualRenderer.enabled = false;
    }

    private void SyncJumpBodyAndShadowVisuals()
    {
        if (playerObject == null || playerSpriteRenderer == null) return;
        EnsureJumpBodyVisual();

        bool visualElevated = jumpHeight > 0.004f || groundElevation > 0.004f || isAnticipatingJump || !isGrounded;
        int groundYOrder = Mathf.RoundToInt(-playerObject.transform.position.y * 20f);

        if (visualElevated && jumpBodyVisualTransform != null && jumpBodyVisualRenderer != null)
        {
            playerSpriteRenderer.forceRenderingOff = true;
            jumpBodyVisualRenderer.enabled = playerSpriteRenderer.enabled;
            jumpBodyVisualRenderer.sprite = playerSpriteRenderer.sprite;
            jumpBodyVisualRenderer.flipX = playerSpriteRenderer.flipX;
            jumpBodyVisualRenderer.flipY = playerSpriteRenderer.flipY;
            jumpBodyVisualRenderer.color = playerSpriteRenderer.color;
            jumpBodyVisualRenderer.sharedMaterial = playerSpriteRenderer.sharedMaterial;
            jumpBodyVisualRenderer.sortingLayerID = playerSpriteRenderer.sortingLayerID;

            // Keep Y-sort accurate against tall trees/pillars; only elevate above currently-cleared overlapped obstacles
            int obstacleBoost = highestPassedObstacleOrder != int.MinValue ? highestPassedObstacleOrder + 6 : int.MinValue;
            int supportBoost = supportingObstacleCol != null ? supportingObstacleSortOrder + 6 : int.MinValue;
            jumpBodyVisualRenderer.sortingOrder = Mathf.Max(groundYOrder, Mathf.Max(obstacleBoost, supportBoost));

            float parentScaleY = Mathf.Max(0.5f, playerObject.transform.localScale.y);
            float crouchDip = isAnticipatingJump ? -0.04f : 0f;
            jumpBodyVisualTransform.localPosition = new Vector3(0f, (jumpHeight + crouchDip) / parentScaleY, 0f);

            if (!isGrounded || isAnticipatingJump)
            {
                PlayerJumpUtility.ComputeJumpVisualScaleAndTilt(
                    jumpVerticalVel,
                    isAnticipatingJump,
                    facingDirection,
                    smoothVelocity,
                    out Vector3 jumpScale,
                    out float tiltDeg);
                jumpBodyVisualTransform.localScale = jumpScale;
                jumpBodyVisualTransform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);
            }
            else
            {
                jumpBodyVisualTransform.localScale = Vector3.one;
                jumpBodyVisualTransform.localRotation = Quaternion.identity;
            }
        }
        else
        {
            playerSpriteRenderer.forceRenderingOff = false;
            if (jumpBodyVisualRenderer != null)
                jumpBodyVisualRenderer.enabled = false;
        }

        // Keep ground shadow planted on floor or elevated obstacle surface and shrink/fade with height
        if (playerShadowTransform != null && (visualElevated || groundElevation > 0.004f))
        {
            float parentScaleX = Mathf.Max(0.5f, playerObject.transform.localScale.x);
            float parentScaleY = Mathf.Max(0.5f, playerObject.transform.localScale.y);
            float heightAboveSupport = Mathf.Max(0f, jumpHeight - groundElevation);
            float airT = Mathf.Clamp01(heightAboveSupport / 0.72f);
            float shrink = Mathf.Lerp(1f, 0.62f, airT);

            playerShadowTransform.rotation = Quaternion.identity;
            playerShadowTransform.localPosition = new Vector3(0f, (groundElevation - 0.05f) / parentScaleY, 0f);
            playerShadowTransform.localScale = new Vector3(
                (shadowBaseLocalScale.x * shrink) / parentScaleX,
                (shadowBaseLocalScale.y * shrink) / parentScaleY,
                shadowBaseLocalScale.z);

            if (shadowSpriteRenderer != null)
            {
                Color c = shadowBaseColor;
                c.a = shadowBaseColor.a * Mathf.Lerp(1f, 0.45f, airT);
                shadowSpriteRenderer.color = c;
                shadowSpriteRenderer.sortingOrder = groundElevation > 0.01f
                    ? Mathf.Max(groundYOrder + 1, supportingObstacleSortOrder + 4)
                    : -300;
            }
        }
        else if (shadowSpriteRenderer != null)
        {
            shadowSpriteRenderer.color = shadowBaseColor;
            shadowSpriteRenderer.sortingOrder = -300;
        }
    }

    private void CleanupJumpState()
    {
        isGrounded = true;
        isAnticipatingJump = false;
        jumpAnticipationTimer = 0f;
        jumpHeight = 0f;
        groundElevation = 0f;
        jumpVerticalVel = 0f;
        jumpPeakHeight = 0f;
        supportingObstacleCol = null;
        supportingObstacleSortOrder = -300;
        pendingSlideVelocity = Vector2.zero;
        RestoreAllIgnoredJumpColliders();

        if (playerSpriteRenderer != null)
            playerSpriteRenderer.forceRenderingOff = false;
        if (jumpBodyVisualRenderer != null)
            jumpBodyVisualRenderer.enabled = false;
        if (shadowSpriteRenderer != null)
        {
            shadowSpriteRenderer.color = shadowBaseColor;
            shadowSpriteRenderer.sortingOrder = -300;
        }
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
        if (isDead || isCutsceneActive || isDashing) return;
        if (!isBasicAttackUnlocked)
        {
            ShowSkillBanner("Pedang masih tertidur — dengarkan gema ingatan di depan!");
            return;
        }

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
        ResetProceduralLocomotionVisuals(true);
        comboStep = (comboStep % 3) + 1;
        lastAttackTime = Time.time;
        queuedAttack = false;
        attackElapsed = 0f;

        Vector2 attackDir = GetCardinalAttackDirection();
        SetFacingFromDirection(attackDir);
        animMoveDirSmooth = attackDir;
        if (playerObject != null)
        {
            LocomotionJuiceUtility.ComputeLongSwordAttackFrame(
                playerObject.transform.position, attackDir, longSwordForwardOffset, attackRange, longSwordWidth, comboStep >= 3,
                out Vector2 apPos, out _, out float apAng);
            LocomotionJuiceUtility.UpdateAttackPointTransform(playerAttackPoint, apPos, apAng);
        }
        if (playerSpriteRenderer != null)
            playerSpriteRenderer.flipX = (Mathf.Abs(attackDir.y) <= 0.5f && attackDir.x < 0f);

        int dmg = comboStep == 1 ? voidSlashDmg1 : comboStep == 2 ? voidSlashDmg2 : voidSlashDmg3;
        string triggerName = comboStep == 1 ? "attack1" : comboStep == 2 ? "attack2" : "attack3";

        // Trigger animasi setelah moveX/moveY diset sinkron ke 4 arah mata angin (Atas, Bawah, Kiri, Kanan)
        if (playerAnimator != null)
        {
            playerAnimator.SetFloat("moveX", attackDir.x);
            playerAnimator.SetFloat("moveY", attackDir.y);
            playerAnimator.SetTrigger(triggerName);
        }

        // Apply resonance bonus
        if (resonanceStacks >= MAX_RESONANCE_STACKS)
        {
            dmg += resonanceEmpowerTrueDmg;
            HealPlayer(resonanceEmpowerHeal);
            resonanceStacks = 0;
            UpdateResonanceUI();
        }

        attackCoroutine = StartCoroutine(AttackRoutine(dmg, DamageType.Physical, comboStep, attackDir));
        PlayCombatAttackClip(comboStep);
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

    private IEnumerator AttackRoutine(int dmg, DamageType type, int step, Vector2 attackDir)
    {
        isAttacking = true;
        attackDir = LocomotionJuiceUtility.SnapToCardinal4(attackDir, lastMoveDir, facingDirection);

        // Lunge mengikuti 4 arah hadap terakhir (Atas, Bawah, Kiri, Kanan) sementara tubuh tetap tegap konsisten
        if (playerRigidbody != null)
            playerRigidbody.velocity = attackDir * (step == 3 ? 3.2f : 1.8f);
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
        LocomotionJuiceUtility.ComputeLongSwordAttackFrame(
            origin,
            attackDir,
            longSwordForwardOffset,
            attackRange,
            longSwordWidth,
            step >= 3,
            out Vector2 hitCenter,
            out Vector2 boxSize,
            out float angleDeg);
        LocomotionJuiceUtility.UpdateAttackPointTransform(playerAttackPoint, hitCenter, angleDeg);

        Collider2D[] hits = Physics2D.OverlapBoxAll(hitCenter, boxSize, angleDeg);
        bool hitAnyEnemy = false;
        foreach (var c in hits)
        {
            var enemy = c.GetComponent<DemonEnemy>();
            if (enemy != null && !enemy.IsDead)
            {
                enemy.TakeDamage(dmg, type, attackDir * (step == 3 ? 1.45f : 1.1f));
                hitAnyEnemy = true;
            }
        }
        if (hitAnyEnemy)
            PlayAttackHitSFX(step == 3 ? 1.0f : 0.90f);

        LocomotionJuiceUtility.SpawnLongSwordSlashVFX(
            this,
            crescentSprite,
            origin,
            attackDir,
            step,
            longSwordForwardOffset,
            attackRange,
            PlayerSortOrder);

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
    // SKILL 1: SHADOW STEP (ULTRA-FAST TRIPLE ZIG-ZAG DASH COMBO — 360° AIM)
    // =========================================================================
    public void PerformShadowStep()
    {
        if (isDead || isCutsceneActive || isCastingSkill || isDashing) return;
        if (!isSkill1Unlocked)
        {
            ShowSkillBanner("Shadow Step masih tersegel (Bangkitkan setelah Wave 1)");
            return;
        }
        if (skill1Timer > 0f)
        {
            ShowSkillBanner($"Skill 1 Cooldown ({skill1Timer:F1}s)");
            return;
        }

        StopBasicAttackForSkill();
        skill1Timer = skill1Cooldown;
        // Putar dash awal ringan bila tidak memakai klip paket penuh; klip skill_2_dash_bayangan disinkronkan di ShadowStepRoutine
        if (clipSkillShadowDash == null)
            PlaySFX(SFXType.Dash);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill1");

        StartCoroutine(ShadowStepRoutine(GetAimDirection()));
    }

    private Quaternion GetDirectionalSpriteRotation(Vector2 dir, bool flippedX)
    {
        if (dir.sqrMagnitude < 0.0001f) return Quaternion.identity;
        Vector2 n = dir.normalized;
        float angle = flippedX
            ? Mathf.Atan2(-n.y, -n.x) * Mathf.Rad2Deg
            : Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg;
        return Quaternion.Euler(0f, 0f, angle);
    }

    private bool HasClearObstacleLine(Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        float dist = delta.magnitude;
        if (dist <= 0.05f) return true;

        RaycastHit2D[] hits = Physics2D.LinecastAll(from, to);
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.CompareTag("Player") || h.collider.CompareTag("Enemy")) continue;
            return false;
        }
        return true;
    }

    private List<DemonEnemy> FindShadowStepTargets(Vector2 origin, Vector2 aimDir, float maxRange)
    {
        Vector2 nDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
        var candidates = new List<(DemonEnemy enemy, float score)>();

        foreach (var e in FindObjectsOfType<DemonEnemy>())
        {
            if (e == null || e.IsDead) continue;
            Vector2 pos = e.transform.position;
            float dist = Vector2.Distance(origin, pos);
            if (dist > maxRange) continue;
            if (!HasClearObstacleLine(origin, pos)) continue;

            Vector2 toE = dist > 0.01f ? (pos - origin) / dist : nDir;
            float dot = Vector2.Dot(toE, nDir);
            // Prioritaskan musuh searah bidikan, namun tetap jangkau musuh terdekat jika berada di sisi lain
            float score = dist - dot * 3.5f;
            candidates.Add((e, score));
        }

        candidates.Sort((a, b) => a.score.CompareTo(b.score));
        var result = new List<DemonEnemy>(Mathf.Min(3, candidates.Count));
        for (int i = 0; i < candidates.Count && result.Count < 3; i++)
            result.Add(candidates[i].enemy);
        return result;
    }

    private void ConfigureShadowStepSegmentPose(Vector2 segDir, Transform shadowTr)
    {
        if (segDir.sqrMagnitude > 0.001f)
        {
            Vector2 n = segDir.normalized;
            if (Mathf.Abs(n.x) > 0.15f)
                facingDirection = n.x >= 0f ? 1 : -1;
            UpdateCardinalFacing(n.x, n.y);

            bool flipX = (facingDirection < 0);
            if (playerSpriteRenderer != null)
                playerSpriteRenderer.flipX = flipX;
            if (playerObject != null)
                playerObject.transform.rotation = GetDirectionalSpriteRotation(n, flipX);
        }

        if (shadowTr != null)
            shadowTr.rotation = Quaternion.identity;
    }

    private IEnumerator ExecuteShadowBlink(Vector2 fromPos, Vector2 toPos, float vanishDuration, Transform shadowTr)
    {
        SpawnPurpleShadowSmokeVFX(fromPos, 0.95f);
        SpawnAfterimage(new Color(0.28f, 0.06f, 0.68f, 0.85f));
        SpawnPurpleShockwaveRing(fromPos, 1.15f, 0.14f);

        if (playerSpriteRenderer != null)
            playerSpriteRenderer.enabled = false;

        if (vanishDuration > 0.005f)
            yield return new WaitForSeconds(vanishDuration);

        if (playerObject != null)
            playerObject.transform.position = new Vector3(toPos.x, toPos.y, 0f);
        if (shadowTr != null)
            shadowTr.rotation = Quaternion.identity;

        if (playerSpriteRenderer != null)
            playerSpriteRenderer.enabled = true;

        SpawnPurpleShadowSmokeVFX(toPos, 0.85f);
        SpawnLightningTrailVFX(fromPos, (toPos - fromPos).sqrMagnitude > 0.01f ? (toPos - fromPos).normalized : Vector2.right, false);
    }

    private IEnumerator ShadowStepRoutine(Vector2 aimDir)
    {
        ResetProceduralLocomotionVisuals(true);
        isCastingSkill = true;
        isDashing = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 startPos = ClampArenaPos(playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero);
        Vector2 baseAimDir = aimDir.sqrMagnitude > 0.01f ? aimDir.normalized : GetAimDirection();

        Transform shadowTr = playerObject != null ? playerObject.transform.Find("Shadow") : null;
        Collider2D playerCol = playerObject != null ? playerObject.GetComponent<Collider2D>() : null;
        if (playerCol != null) playerCol.enabled = false;

        List<DemonEnemy> targets = FindShadowStepTargets(startPos, baseAimDir, skill1SearchRange);
        Vector2 primaryDir = baseAimDir;
        if (targets.Count > 0 && targets[0] != null)
        {
            Vector2 toPrimary = (Vector2)targets[0].transform.position - startPos;
            if (toPrimary.sqrMagnitude > 0.02f)
                primaryDir = toPrimary.normalized;
        }

        ConfigureShadowStepSegmentPose(primaryDir, shadowTr);

        // Phase 0: Persiapan singkat + listrik ungu sebelum teleport-dash pertama
        SpawnLightningTrailVFX(startPos, primaryDir, false);
        yield return new WaitForSeconds(Mathf.Min(0.05f, skill1PrepDuration));

        if (clipSkillShadowDash != null)
            PlaySkillClip(clipSkillShadowDash, 0.95f, 0f);

        int dmgDash1 = Mathf.Max(15, Mathf.RoundToInt(skill1Damage * 0.55f));
        int dmgDash2 = Mathf.Max(18, Mathf.RoundToInt(skill1Damage * 0.65f));
        int dmgDash3 = Mathf.Max(25, skill1Damage);

        float fastDash1 = Mathf.Clamp(skill1DashDuration, 0.08f, 0.13f);
        float fastDash2 = Mathf.Clamp(skill1Dash2Duration, 0.08f, 0.13f);
        float fastDash3 = Mathf.Clamp(skill1Dash3Duration, 0.09f, 0.15f);

        int[] dashDamages = { dmgDash1, dmgDash2, dmgDash3 };
        float[] dashDurations = { fastDash1, fastDash2, fastDash3 };
        Vector2 currentPos = startPos;
        Vector2 lastDashDir = primaryDir;

        if (targets.Count > 0)
        {
            // MODE TARGET MUSUH: Teleport kilat ke jarak serang musuh -> 3x dash cepat menembus / zig-zag!
            DemonEnemy e0 = targets[0];
            DemonEnemy e1 = targets.Count >= 2 && targets[1] != null ? targets[1] : e0;
            DemonEnemy e2 = targets.Count >= 3 && targets[2] != null ? targets[2] : e1;
            DemonEnemy[] stepEnemies = { e0, e1, e2 };
            Vector2 lastKnownTargetPos = e0 != null ? (Vector2)e0.transform.position : ClampArenaSegment(startPos, startPos + baseAimDir * 3.0f);

            for (int step = 0; step < 3; step++)
            {
                DemonEnemy stepTarget = stepEnemies[step];
                if (stepTarget != null && !stepTarget.IsDead)
                    lastKnownTargetPos = stepTarget.transform.position;

                // Teleport kilat menuju musuh jika jarak awal/antar-musuh cukup jauh, atau blink pivot antar-dash
                float distToTarget = Vector2.Distance(currentPos, lastKnownTargetPos);
                float blinkThreshold = step == 0 ? 2.4f : 4.2f;
                if (distToTarget > blinkThreshold)
                {
                    Vector2 approachDir = (lastKnownTargetPos - currentPos).normalized;
                    Vector2 blinkTarget = ClampArenaSegment(currentPos, lastKnownTargetPos - approachDir * 1.85f);
                    yield return StartCoroutine(ExecuteShadowBlink(currentPos, blinkTarget, step == 0 ? 0.028f : 0.024f, shadowTr));
                    currentPos = blinkTarget;
                }
                else if (step > 0)
                {
                    yield return StartCoroutine(ExecuteShadowBlink(currentPos, currentPos, 0.018f, shadowTr));
                }

                bool isFinal = (step == 2);
                Vector2 segDir = (lastKnownTargetPos - currentPos).sqrMagnitude > 0.01f
                    ? (lastKnownTargetPos - currentPos).normalized
                    : (step == 1 ? -lastDashDir : lastDashDir);
                Vector2 perp = new Vector2(-segDir.y, segDir.x);
                float lateralOffset = (targets.Count == 1 && !isFinal) ? (step == 0 ? 0.95f : -0.95f) : 0f;
                float passDist = isFinal ? 1.80f : 1.45f;

                Vector2 stepEnd = ClampArenaSegment(currentPos, lastKnownTargetPos + segDir * passDist + perp * lateralOffset);
                lastDashDir = (stepEnd - currentPos).sqrMagnitude > 0.01f ? (stepEnd - currentPos).normalized : segDir;
                ConfigureShadowStepSegmentPose(lastDashDir, shadowTr);

                if (step > 0 && clipSkillShadowDash == null)
                    PlaySFX(isFinal ? SFXType.Dash : SFXType.Slash);

                yield return StartCoroutine(ExecuteShadowStepDash(
                    currentPos, stepEnd, lastDashDir, dashDurations[step], dashDamages[step], isFinal, shadowTr));
                currentPos = stepEnd;
            }
        }
        else
        {
            // MODE TANPA MUSUH: Teleport-blink singkat lalu 3x dash zig-zag cepat ke arah bidikan
            Vector2 perp = new Vector2(-baseAimDir.y, baseAimDir.x);
            float segDist = Mathf.Max(2.2f, Mathf.Max(skill1DashDistance * 0.45f, skill1DashSpeed * 0.085f));
            Vector2[] zigOffsets =
            {
                baseAimDir * segDist + perp * 1.15f,
                baseAimDir * (segDist * 0.95f) - perp * 2.10f,
                baseAimDir * (segDist * 1.15f) + perp * 0.95f
            };

            Vector2 blinkStart = ClampArenaSegment(currentPos, currentPos + baseAimDir * 0.95f);
            yield return StartCoroutine(ExecuteShadowBlink(currentPos, blinkStart, 0.024f, shadowTr));
            currentPos = blinkStart;

            for (int step = 0; step < 3; step++)
            {
                if (step > 0)
                    yield return StartCoroutine(ExecuteShadowBlink(currentPos, currentPos, 0.018f, shadowTr));

                bool isFinal = (step == 2);
                Vector2 stepEnd = ClampArenaSegment(currentPos, currentPos + zigOffsets[step]);
                lastDashDir = (stepEnd - currentPos).sqrMagnitude > 0.01f ? (stepEnd - currentPos).normalized : baseAimDir;
                ConfigureShadowStepSegmentPose(lastDashDir, shadowTr);

                if (step > 0 && clipSkillShadowDash == null)
                    PlaySFX(isFinal ? SFXType.Dash : SFXType.Slash);

                yield return StartCoroutine(ExecuteShadowStepDash(
                    currentPos, stepEnd, lastDashDir, dashDurations[step], dashDamages[step], isFinal, shadowTr));
                currentPos = stepEnd;
            }
        }

        // Phase 4: Skid mulus setelah dash ke-3 & kembalikan rotasi karakter tegak
        Vector2 skidEnd = ClampArenaSegment(currentPos, currentPos + lastDashDir * 0.45f);
        Quaternion startRot = playerObject != null ? playerObject.transform.rotation : Quaternion.identity;
        float skidDur = Mathf.Clamp(skill1SkidDuration, 0.06f, 0.11f);
        float skidElapsed = 0f;
        float skidGhost = 0f;
        while (skidElapsed < skidDur)
        {
            skidElapsed += Time.deltaTime;
            float st = Mathf.Clamp01(skidElapsed / Mathf.Max(0.01f, skidDur));
            float easeOut = 1f - Mathf.Pow(1f - st, 2f);
            if (playerObject != null)
            {
                Vector2 cur = Vector2.Lerp(currentPos, skidEnd, easeOut);
                playerObject.transform.position = new Vector3(cur.x, cur.y, 0f);
                playerObject.transform.rotation = Quaternion.Slerp(startRot, Quaternion.identity, easeOut);
            }
            if (shadowTr != null) shadowTr.rotation = Quaternion.identity;
            skidGhost += Time.deltaTime;
            if (skidGhost >= 0.04f)
            {
                skidGhost = 0f;
                SpawnAfterimage(new Color(0.28f, 0.05f, 0.65f, 0.42f));
            }
            yield return null;
        }
        if (playerObject != null)
        {
            playerObject.transform.position = new Vector3(skidEnd.x, skidEnd.y, 0f);
            playerObject.transform.rotation = Quaternion.identity;
        }
        if (shadowTr != null) shadowTr.rotation = Quaternion.identity;

        SetFacingFromDirection(lastDashDir);
        if (playerCol != null) playerCol.enabled = true;
        isInvincible = false;
        isDashing = false;
        isCastingSkill = false;
    }

    private IEnumerator ExecuteShadowStepDash(Vector2 fromPos, Vector2 toPos, Vector2 dir, float duration, int damage, bool finalCrossFlare, Transform shadowTr = null)
    {
        HashSet<DemonEnemy> hitSet = new HashSet<DemonEnemy>();
        if (dir.sqrMagnitude <= 0.001f)
            dir = (toPos - fromPos).sqrMagnitude > 0.001f ? (toPos - fromPos).normalized : GetAimDirection();
        dir.Normalize();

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
            if (shadowTr != null)
                shadowTr.rotation = Quaternion.identity;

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
                if (clipSkillShadowDash == null) PlaySFX(SFXType.Slash);
                CameraShake(0.24f, 0.14f);
                SpawnSkill1CrossFlareVFX(cur + dir * 1.05f, dir);
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(cur, skill1HitRadius);
            bool hitNewEnemy = false;
            foreach (var c in hits)
            {
                var e = c.GetComponent<DemonEnemy>();
                if (e != null && !e.IsDead && hitSet.Add(e))
                {
                    e.TakeDamage(damage, DamageType.Physical, dir * (finalCrossFlare ? 1.8f : 0.9f));
                    e.ApplySlow(0.4f, skill1SlowDuration);
                    SpawnLightningTrailVFX(e.transform.position, dir);
                    hitNewEnemy = true;
                }
            }
            if (hitNewEnemy) PlayAttackHitSFX(0.88f);
            yield return null;
        }

        if (playerObject != null)
            playerObject.transform.position = new Vector3(toPos.x, toPos.y, 0f);
        if (!finalCrossFlare)
            SpawnCrescentVFX(toPos, dir);
    }

    // =========================================================================
    // SKILL 2: DARK BIND (360° AIM)
    // =========================================================================
    public void PerformDarkBind()
    {
        if (isDead || isCutsceneActive || isCastingSkill || isDashing) return;
        if (!isSkill2Unlocked)
        {
            ShowSkillBanner("Dark Bind masih tersegel (Bangkitkan setelah Wave 2)");
            return;
        }
        if (skill2Timer > 0f) return;
        if (currentMana < skill2ManaCost)
        {
            ShowSkillBanner($"MP Kurang! Butuh {skill2ManaCost} MP");
            return;
        }

        StopBasicAttackForSkill();
        skill2Timer = skill2Cooldown;
        currentMana -= skill2ManaCost;
        // Sinkronisasi pengisian (0.48-0.72s) -> jeda hover (0.72-0.96s) -> ledakan duri void di 1.00s tepat saat slam (0.50s)
        if (clipSkillVoid != null)
            PlaySkillClip(clipSkillVoid, 0.95f, 0.48f);
        else
            PlaySFX(SFXType.DarkBind);

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill2");

        StartCoroutine(DarkBindRoutine(GetAimDirection(), GetAimTargetPosition(2.8f)));
    }

    private IEnumerator DarkBindRoutine(Vector2 aimDir, Vector2 aimedTargetPos)
    {
        ResetProceduralLocomotionVisuals(true);
        isCastingSkill = true;
        isAttacking = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 startPos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        SetFacingFromDirection(aimDir);

        // Phase 1: Charge void orb di posisi awal (frame 0-2)
        yield return new WaitForSeconds(0.24f);

        // Tentukan titik impact tepat ke arah input bidikan 8-arah
        Vector2 impactPos = ClampArenaPos(aimedTargetPos);

        Vector2 jumpDir = (impactPos - startPos).sqrMagnitude > 0.01f
            ? (impactPos - startPos).normalized
            : aimDir;
        SetFacingFromDirection(jumpDir);
        if (playerSpriteRenderer != null) playerSpriteRenderer.flipX = (facingDirection < 0);

        // Jejak bayangan & kilat arah bidikan menuju titik teleport
        SpawnAfterimage();
        SpawnLightningTrailVFX(Vector2.Lerp(startPos, impactPos, 0.5f), jumpDir);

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

        // Efek hantaman: bunyi mendarat keras + guncangan kamera + lingkaran runik + ledakan void burst
        PlayStepClip(clipLandHard, 0.70f, 1f);
        CameraShake(0.28f, 0.24f);
        SpawnRunicCircleVFX(impactPos, skill2Radius);
        SpawnVoidBurstVFX(impactPos);

        // Damage + Root semua musuh di area impact
        Collider2D[] hits = Physics2D.OverlapCircleAll(impactPos, skill2Radius);
        bool hitAnyEnemy = false;
        foreach (var c in hits)
        {
            var e = c.GetComponent<DemonEnemy>();
            if (e != null && !e.IsDead)
            {
                Vector2 kb = ((Vector2)e.transform.position - impactPos).normalized;
                e.TakeDamage(skill2Damage, DamageType.Magic, kb * 1.5f);
                e.ApplyRoot(skill2RootDuration);
                hitAnyEnemy = true;
            }
        }
        if (hitAnyEnemy) PlayAttackHitSFX(0.95f);

        // Phase 4: Recovery stance (frame 5)
        yield return new WaitForSeconds(0.30f);
        isInvincible = false;
        isAttacking = false;
        isCastingSkill = false;
    }

    // =========================================================================
    // SKILL 3: SHADOW BLITZ & MUTILATION (4-PHASE DASH + FINISHER — 360° AIM)
    // =========================================================================
    public void PerformShadowBlitz()
    {
        if (isDead || isCutsceneActive || isCastingSkill || isDashing) return;
        if (!isSkill3Unlocked)
        {
            ShowSkillBanner("Shadow Blitz masih tersegel (Bangkitkan di Zona Terakhir)");
            return;
        }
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
        if (clipDash != null)
            PlayCombatClip(clipDash, 0.72f, 0.96f, 1.04f);
        else
            PlaySFX(SFXType.ShadowBlitz);
        Debug.Log("[Skill3] Shadow Blitz activated!");

        if (playerAnimator != null)
            playerAnimator.SetTrigger("skill3");

        Vector2 aimDir = GetAimDirection();
        Vector2 aimTarget = GetAimTargetPosition(3.4f);
        StartCoroutine(ShadowBlitzRoutine(aimDir, aimTarget));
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

    private DemonEnemy FindAimedLivingEnemy(Vector2 origin, Vector2 aimTarget, Vector2 aimDir, float maxRange)
    {
        DemonEnemy best = null;
        float bestScore = float.MaxValue;
        Vector2 nDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;

        foreach (var e in FindObjectsOfType<DemonEnemy>())
        {
            if (e == null || e.IsDead) continue;
            Vector2 ePos = e.transform.position;
            Vector2 toEnemy = ePos - origin;
            float distFromOrigin = toEnemy.magnitude;
            if (distFromOrigin > maxRange) continue;

            float forwardProj = Vector2.Dot(toEnemy, nDir);
            float rayPerp = Mathf.Abs(toEnemy.x * (-nDir.y) + toEnemy.y * nDir.x);
            if (forwardProj > 0.35f && Vector2.Dot(toEnemy.normalized, nDir) >= 0.80f && rayPerp <= 1.6f)
            {
                float score = rayPerp + distFromOrigin * 0.25f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = e;
                }
            }
        }
        return best;
    }

    private void InitializeMapBoundsFromGround()
    {
        var groundObj = GameObject.Find("Courtyard_Ground");
        if (groundObj != null)
        {
            var sr = groundObj.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                Bounds b = sr.bounds;
                mapMinX = b.min.x;
                mapMaxX = b.max.x;
                mapMinY = b.min.y;
                mapMaxY = b.max.y;
                arenaMinX = b.min.x + 2.4f;
                arenaMaxX = b.max.x - 2.2f;
                arenaMinY = b.min.y + 1.1f;
                arenaMaxY = b.max.y - 1.4f;
            }
        }

        if (mainCamera != null && playerObject != null)
        {
            Vector3 snap = GetClampedCameraTarget(playerObject.transform.position);
            mainCamera.transform.position = snap;
        }
    }

    private Vector2 ClampArenaPos(Vector2 p)
    {
        Vector2 origin = playerObject != null ? (Vector2)playerObject.transform.position : p;
        return ClampArenaSegment(origin, p);
    }

    private Vector2 ClampArenaSegment(Vector2 origin, Vector2 p)
    {
        Vector2 clamped = new Vector2(
            Mathf.Clamp(p.x, arenaMinX, arenaMaxX),
            Mathf.Clamp(p.y, arenaMinY, arenaMaxY)
        );

        // Hormati collider penghalang map (sungai, tembok kastil, batas arena) saat dash/blink
        Vector2 delta = clamped - origin;
        float dist = delta.magnitude;
        if (dist > 0.05f)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(origin, clamped);
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.collider.CompareTag("Player") || h.collider.CompareTag("Enemy")) continue;
                Vector2 safePos = h.point - (delta / dist) * 0.45f;
                clamped = new Vector2(
                    Mathf.Clamp(safePos.x, arenaMinX, arenaMaxX),
                    Mathf.Clamp(safePos.y, arenaMinY, arenaMaxY)
                );
                break;
            }
        }
        return clamped;
    }

    private IEnumerator ShadowBlitzRoutine(Vector2 aimDir, Vector2 aimTarget)
    {
        ResetProceduralLocomotionVisuals(true);
        isCastingSkill = true;
        isAttacking = true;
        isInvincible = true;
        if (playerRigidbody != null) playerRigidbody.velocity = Vector2.zero;
        smoothVelocity = Vector2.zero;

        Vector2 startPos = ClampArenaPos(playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero);
        Vector2 baseAimDir = aimDir.sqrMagnitude > 0.01f ? aimDir.normalized : GetAimDirection();
        DemonEnemy targetEnemy = FindAimedLivingEnemy(startPos, aimTarget, baseAimDir, skill3SearchRange);

        // Pertahankan arah bidikan 8-arah murni agar skill meluncur tepat ke arah input karakter
        Vector2 forwardDir = baseAimDir;

        SetFacingFromDirection(forwardDir);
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
        // FASE 2 (0.22..0.48s): Teleport Behind Enemy / Aim Point -> Rapid Piercing Thrust -> Star-Burst Impact
        // -----------------------------------------------------------------
        Vector2 enemyAnchor = (targetEnemy != null && !targetEnemy.IsDead)
            ? (Vector2)targetEnemy.transform.position
            : ClampArenaPos(aimTarget);

        if (Vector2.Distance(enemyAnchor, startPos) < 0.4f)
            enemyAnchor = ClampArenaPos(startPos + forwardDir * 3.4f);

        float behindOffset = Mathf.Max(1.6f, skill3PassThroughOffset);
        Vector2 behindPos = ClampArenaPos(enemyAnchor + forwardDir * behindOffset);
        if (Vector2.Distance(behindPos, enemyAnchor) < 1.15f)
            behindPos = ClampArenaPos(enemyAnchor - forwardDir * behindOffset);

        Vector2 backstabDir = (enemyAnchor - behindPos).sqrMagnitude > 0.02f
            ? (enemyAnchor - behindPos).normalized
            : -forwardDir;

        if (playerObject != null)
            playerObject.transform.position = new Vector3(behindPos.x, behindPos.y, 0f);
        SetFacingFromDirection(backstabDir);
        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.flipX = (facingDirection < 0);
            playerSpriteRenderer.enabled = true;
        }
        SpawnPurpleShadowSmokeVFX(behindPos, 1.25f);
        if (clipSkillNeon != null)
            PlayCombatClip(clipSkillNeon, 0.88f, 1f, 1f);
        else
            PlaySFX(SFXType.Dash);

        Vector2 thrustEnd = ClampArenaPos(enemyAnchor + backstabDir * 0.85f);
        yield return StartCoroutine(ExecutePierceDash(
            behindPos, thrustEnd, skill3Dash1Duration, skill3Pierce1Damage,
            0.18f, backstabDir, false));

        // Sharp Violet Star-Burst Impact right on connect
        Vector2 impactPoint = (targetEnemy != null && !targetEnemy.IsDead)
            ? Vector2.Lerp(thrustEnd, (Vector2)targetEnemy.transform.position, 0.65f)
            : thrustEnd + backstabDir * 0.55f;

        float backstabAng = Mathf.Atan2(backstabDir.y, backstabDir.x) * Mathf.Rad2Deg;
        SpawnCrossFlareBurst("VFX_Skill3BackstabStar", impactPoint, backstabDir, 2.35f, 3.2f, 0.24f, true,
            backstabAng, backstabAng + 90f);
        SpawnPurpleShockwaveRing(impactPoint, 2.0f, 0.20f);
        ApplyRadiusPierceDamage(impactPoint, skill3DashHitRadius + 0.5f, skill3Pierce2Damage, backstabDir * 1.4f);
        CameraShake(0.32f, 0.16f);
        if (clipSkillNeon == null) PlaySFX(SFXType.Slash);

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

        Vector2 originFaceDir = forwardDir;
        if (originFaceDir.sqrMagnitude < 0.01f) originFaceDir = GetAimDirection();
        SetFacingFromDirection(originFaceDir);
        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.flipX = (facingDirection < 0);
            playerSpriteRenderer.enabled = true;
        }
        SpawnPurpleShadowSmokeVFX(startPos, 1.30f);

        if (dimSr != null)
            dimSr.color = new Color(0.02f, 0.0f, 0.06f, 0.84f);

        // Sinkronisasi puncak ledakan bintang skill_4_serangan_energi (0.68s) tepat di momen Fase 4 explosion (~0.52s lagi)
        if (clipSkillEnergy != null)
            PlaySkillClip(clipSkillEnergy, 1.0f, 0.16f);
        else
            PlaySFX(SFXType.DarkBind);
        StartCoroutine(SpawnBladeLightningChargeVFX(startPos, originFaceDir, skill3FinisherSlashDuration));
        yield return new WaitForSeconds(skill3FinisherSlashDuration);

        // -----------------------------------------------------------------
        // FASE 4 (0.96..1.42s): Massive Screen-Filling Purple Energy Slash Explosion (360° AIM)
        // -----------------------------------------------------------------
        float swingTime = Mathf.Max(0.10f, skill3FinisherBlastDuration * 0.35f);
        Vector2 swingEnd = ClampArenaPos(startPos + originFaceDir * 0.85f);
        if (clipSkillEnergy == null) PlaySFX(SFXType.Slash);
        else PlayCombatClip(clipAttack3, 0.72f, 0.95f, 1.02f);
        SpawnUpwardCrescentSlashVFX(startPos, originFaceDir);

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

        Vector2 explosionCenter = ClampArenaPos(swingEnd + originFaceDir * 2.1f);
        if (targetEnemy != null && !targetEnemy.IsDead)
            explosionCenter = Vector2.Lerp(explosionCenter, (Vector2)targetEnemy.transform.position, 0.50f);

        SpawnScreenFillingPurpleExplosionVFX(explosionCenter, originFaceDir);
        ApplyFinisherDamage(explosionCenter, skill3FinisherRadius, skill3FinisherDamage, originFaceDir);
        CameraShake(0.58f, 0.44f);
        if (clipSkillEnergy == null) PlaySFX(SFXType.Ultimate);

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
        Vector2 settleEnd = ClampArenaPos(settleStart + originFaceDir * 0.38f);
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
        SetFacingFromDirection(originFaceDir);
        Time.timeScale = 1f;
        isInvincible = false;
        isAttacking = false;
        isCastingSkill = false;
    }

    private void ApplyRadiusPierceDamage(Vector2 center, float radius, int damage, Vector2 knockback)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        bool hitAny = false;
        foreach (var c in hits)
        {
            var e = c.GetComponent<DemonEnemy>();
            if (e != null && !e.IsDead)
            {
                e.TakeDamage(damage, DamageType.Physical, knockback);
                SpawnLightningTrailVFX(e.transform.position, knockback.sqrMagnitude > 0.01f ? knockback : Vector2.right, true);
                hitAny = true;
            }
        }
        if (hitAny) PlayAttackHitSFX(0.92f);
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
            bool hitNewEnemy = false;
            foreach (var c in hits)
            {
                var e = c.GetComponent<DemonEnemy>();
                if (e != null && !e.IsDead && hitSet.Add(e))
                {
                    e.TakeDamage(damage, DamageType.Physical, moveDir.normalized * 1.35f);
                    SpawnLightningTrailVFX(e.transform.position, moveDir);
                    hitNewEnemy = true;
                    if (!triggeredShake)
                    {
                        triggeredShake = true;
                        CameraShake(shakeMag, 0.12f);
                    }
                }
            }
            if (hitNewEnemy) PlayAttackHitSFX(0.88f);
            yield return null;
        }

        if (playerObject != null)
            playerObject.transform.position = new Vector3(toPos.x, toPos.y, 0f);
    }

    private void ApplyFinisherDamage(Vector2 center, float radius, int damage, Vector2 fallbackDir)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        bool hitAny = false;
        foreach (var c in hits)
        {
            var e = c.GetComponent<DemonEnemy>();
            if (e != null && !e.IsDead)
            {
                Vector2 kb = ((Vector2)e.transform.position - center).normalized;
                if (kb.sqrMagnitude < 0.01f) kb = fallbackDir.sqrMagnitude > 0.01f ? fallbackDir.normalized : GetAimDirection();
                e.TakeDamage(damage, DamageType.True, kb * 3.0f);
                hitAny = true;
            }
        }
        if (hitAny) PlayAttackHitSFX(1.0f);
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
        CleanupJumpState();
        if (playerObject != null) playerObject.transform.rotation = Quaternion.identity;

        if (playerAnimator != null)
            playerAnimator.SetTrigger("Die");

        PlaySFX(SFXType.Death);
        StartCoroutine(GameOverRoutine());
    }

    private IEnumerator GameOverRoutine()
    {
        float fadeStart = bgmAudioSource != null ? bgmAudioSource.volume : 0f;
        float t = 0f;
        while (t < 1.8f)
        {
            t += Time.deltaTime;
            if (bgmAudioSource != null && bgmAudioSource.isPlaying)
                bgmAudioSource.volume = Mathf.Lerp(fadeStart, 0f, Mathf.Clamp01(t / 1.2f));
            yield return null;
        }
        SceneManager.LoadScene("Main Menu");
    }

    // =========================================================================
    // ORIGIN RESONANCE STACK & AUTOMATIC XP / LEVELING (FLAT 500 XP PER LEVEL)
    // =========================================================================
    private int killCount = 0;
    public int KillCount => killCount;
    public int CurrentLevel => playerLevel;
    public int CurrentXp => currentXp;

    /// <summary>XP yang dibutuhkan untuk naik ke level berikutnya selalu tetap 500 XP (Lv 1->2, Lv 2->3, dst.).</summary>
    public int GetRequiredXpForNextLevel()
    {
        return xpPerLevel > 0 ? xpPerLevel : 500;
    }

    public int GetKillXpReward(DemonEnemy.EnemyArchetype kind)
    {
        switch (kind)
        {
            case DemonEnemy.EnemyArchetype.BossDemonSlime: return xpPerBossKill;
            case DemonEnemy.EnemyArchetype.DemonGuard:     return xpPerGuardKill;
            default:                                       return xpPerSkeletonKill;
        }
    }

    public void AddResonanceStack()
    {
        resonanceStacks = Mathf.Min(resonanceStacks + 1, MAX_RESONANCE_STACKS);
        UpdateResonanceUI();
    }

    public void RegisterEnemyKill()
    {
        killCount++;
    }

    /// <summary>Dipanggil otomatis saat musuh mati: tambah stack Pasif & XP otomatis.</summary>
    public void RewardEnemyKill(DemonEnemy.EnemyArchetype kind, Vector2 worldPos)
    {
        AddResonanceStack();
        AddExperience(GetKillXpReward(kind), worldPos);
    }

    /// <summary>Menambah XP secara otomatis dan langsung memproses Level Up setiap mencapai 500 XP.</summary>
    public void AddExperience(int amount, Vector2? killWorldPos = null)
    {
        if (amount <= 0 || isDead) return;

        if (killWorldPos.HasValue)
            SpawnXpPopupText(killWorldPos.Value, $"+{amount} XP");

        int required = GetRequiredXpForNextLevel();
        currentXp += amount;

        int gainedLevels = 0;
        while (currentXp >= required)
        {
            currentXp -= required;
            gainedLevels++;
            ApplySingleLevelUpGrowth();
        }

        if (gainedLevels > 0)
            OnPlayerLeveledUp(gainedLevels);

        UpdateHUDValues();
    }

    private void ApplySingleLevelUpGrowth()
    {
        playerLevel++;
        maxHealth += hpPerLevelGain;
        maxMana   += mpPerLevelGain;
        currentHealth = maxHealth;
        currentMana   = maxMana;

        voidSlashDmg1 += 4;
        voidSlashDmg2 += 5;
        voidSlashDmg3 += 8;
        skill1Damage += 6;
        skill2Damage += 8;
        skill3Pierce1Damage += 5;
        skill3Pierce2Damage += 5;
        skill3FinisherDamage += 12;
    }

    private void OnPlayerLeveledUp(int gainedLevels)
    {
        Vector2 pPos = playerObject != null ? (Vector2)playerObject.transform.position : Vector2.zero;
        SpawnVoidBurstVFX(pPos);
        SpawnPurpleShockwaveRing(pPos, 2.8f, 0.42f);
        CameraShake(0.18f, 0.14f);

        int hpGain = hpPerLevelGain * gainedLevels;
        int mpGain = mpPerLevelGain * gainedLevels;
        ShowLevelUpToast($"LEVEL UP!  Lv. {playerLevel}  (+{hpGain} HP · +{mpGain} MP · +ATK)");
    }

    private void SpawnXpPopupText(Vector2 worldPos, string message)
    {
        var go = new GameObject("VFX_XpPopup");
        go.transform.position = new Vector3(worldPos.x, worldPos.y + 0.85f, 0f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = message;
        tmp.fontSize = 3.4f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.86f, 0.30f, 1f);
        tmp.outlineWidth = 0.24f;
        tmp.outlineColor = new Color32(14, 8, 24, 255);
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = PlayerSortOrder + 25;
        StartCoroutine(AnimateFloatingXpPopup(go, tmp));
    }

    private IEnumerator AnimateFloatingXpPopup(GameObject go, TextMeshPro tmp)
    {
        float dur = 0.95f;
        float t = 0f;
        Vector3 startPos = go.transform.position;
        Color baseCol = tmp.color;
        while (t < dur && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            go.transform.position = startPos + new Vector3(0f, p * 0.95f, 0f);
            float alpha = p < 0.6f ? 1f : 1f - ((p - 0.6f) / 0.4f);
            tmp.color = new Color(baseCol.r, baseCol.g, baseCol.b, alpha);
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void ShowLevelUpToast(string message)
    {
        var canvasGo = GameObject.Find("Canvas_HUD");
        if (canvasGo == null)
        {
            ShowSkillBanner(message);
            return;
        }

        if (levelUpToastRoot == null)
        {
            levelUpToastRoot = new GameObject("Panel_LevelUpToast", typeof(RectTransform), typeof(Image));
            levelUpToastRoot.transform.SetParent(canvasGo.transform, false);
            var rt = levelUpToastRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -58f);
            rt.sizeDelta = new Vector2(460f, 38f);

            var bg = levelUpToastRoot.GetComponent<Image>();
            bg.color = new Color(0.14f, 0.07f, 0.24f, 0.94f);
            bg.raycastTarget = false;
            var outline = levelUpToastRoot.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.80f, 0.25f, 0.96f);
            outline.effectDistance = new Vector2(1.8f, -1.8f);

            var txtGo = new GameObject("Txt_LevelUp", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(levelUpToastRoot.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 2f); trt.offsetMax = new Vector2(-12f, -2f);
            levelUpToastText = txtGo.GetComponent<TextMeshProUGUI>();
            StyleHudText(levelUpToastText, GetSharpHudFont(), 16f, TextAlignmentOptions.Center,
                new Color(1f, 0.88f, 0.36f, 1f), new Color32(12, 6, 20, 255), 0.24f);
        }

        levelUpToastText.text = message;
        levelUpToastRoot.SetActive(true);
        if (levelUpToastCoroutine != null) StopCoroutine(levelUpToastCoroutine);
        levelUpToastCoroutine = StartCoroutine(HideLevelUpToastDelayed(2.4f));
    }

    private IEnumerator HideLevelUpToastDelayed(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (levelUpToastRoot != null) levelUpToastRoot.SetActive(false);
        levelUpToastCoroutine = null;
    }

    public void ShowZoneBurstFX(Vector2 pos)
    {
        SpawnVoidBurstVFX(pos);
        SpawnPurpleShockwaveRing(pos, 2.1f, 0.28f);
    }

    private void UpdateResonanceUI()
    {
        bool ready = resonanceStacks >= MAX_RESONANCE_STACKS;
        for (int i = 0; i < resonanceStarImages.Length; i++)
        {
            if (resonanceStarImages[i] == null) continue;
            bool active = i < resonanceStacks;
            resonanceStarImages[i].color = ready
                ? new Color(1f, 0.86f, 0.40f, 1f)
                : active
                    ? new Color(0.84f, 0.45f, 1f, 1f)
                    : new Color(0.45f, 0.40f, 0.62f, 0.72f);
        }

        if (resonanceStatusText != null)
        {
            resonanceStatusText.text = ready ? "SIAP!" : $"{resonanceStacks}/{MAX_RESONANCE_STACKS}";
            resonanceStatusText.color = ready
                ? new Color(1f, 0.86f, 0.38f, 1f)
                : new Color(0.86f, 0.78f, 1f, 1f);
        }
    }

    // =========================================================================
    // HUD (ENHANCED TOP-LEFT CARD: PORTRAIT + HP + MP + XP + PASSIVE)
    // =========================================================================
    private void InitHUD()
    {
        EnhanceTopLeftHUD();

        if (hpSlider != null) { hpSlider.minValue = 0; hpSlider.maxValue = maxHealth; }
        if (mpSlider != null) { mpSlider.minValue = 0; mpSlider.maxValue = maxMana; }
        if (xpSlider != null) { xpSlider.minValue = 0; xpSlider.maxValue = GetRequiredXpForNextLevel(); }
        RefreshSkillLockVisuals();
        UpdateResonanceUI();
        UpdateHUDValues();
        EnsureMinimapPlayerMarker();
    }

    private TMP_FontAsset GetSharpHudFont()
    {
        var sharp = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (sharp != null) return sharp;
        return levelText != null ? levelText.font : TMP_Settings.defaultFontAsset;
    }

    private static void StyleHudText(
        TMP_Text tmp,
        TMP_FontAsset fontAsset,
        float fontSize,
        TextAlignmentOptions align,
        Color color,
        Color32 outlineColor,
        float outlineWidth = 0.24f)
    {
        if (tmp == null) return;
        if (fontAsset != null && tmp.font != fontAsset)
            tmp.font = fontAsset;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.color = color;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        tmp.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
        tmp.outlineWidth = outlineWidth;
        tmp.outlineColor = outlineColor;
    }

    private Sprite GetOrCreateResonanceCrystalSprite()
    {
        if (resonanceCrystalSprite != null) return resonanceCrystalSprite;

        const int sz = 32;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixels = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = Mathf.Abs(x - c) / c;
                float dy = Mathf.Abs(y - c) / c;
                float starDist = Mathf.Pow(dx, 0.72f) + Mathf.Pow(dy, 0.72f);
                if (starDist > 0.96f)
                {
                    pixels[y * sz + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float aa = Mathf.Clamp01((0.96f - starDist) * 14f);
                Color col = starDist >= 0.78f
                    ? new Color(0.95f, 0.90f, 1f, 0.98f)
                    : Color.Lerp(Color.white, new Color(0.84f, 0.78f, 1f, 1f), starDist / 0.78f);

                col.a *= aa;
                pixels[y * sz + x] = col;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        resonanceCrystalSprite = Sprite.Create(tex, new Rect(0f, 0f, sz, sz), new Vector2(0.5f, 0.5f), 32f);
        return resonanceCrystalSprite;
    }

    private static void ConfigureSliderVisual(Slider s, Vector2 pos, Vector2 size, Color bgColor, Color fillColor, Color borderColor)
    {
        if (s == null) return;
        var rt = s.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        var bgTr = s.transform.Find("Background");
        if (bgTr != null)
        {
            var bgImg = bgTr.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = bgColor;
                bgImg.raycastTarget = false;
            }
            var outl = bgTr.GetComponent<Outline>() ?? bgTr.gameObject.AddComponent<Outline>();
            outl.effectColor = borderColor;
            outl.effectDistance = new Vector2(1.2f, -1.2f);
        }

        var fillAreaTr = s.transform.Find("Fill Area");
        if (fillAreaTr is RectTransform faRt)
        {
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(2f, 2f);
            faRt.offsetMax = new Vector2(-2f, -2f);
        }

        if (s.fillRect != null)
        {
            s.fillRect.anchorMin = Vector2.zero;
            s.fillRect.anchorMax = Vector2.one;
            s.fillRect.offsetMin = Vector2.zero;
            s.fillRect.offsetMax = Vector2.zero;
            var fillImg = s.fillRect.GetComponent<Image>();
            if (fillImg != null)
            {
                fillImg.color = fillColor;
                fillImg.raycastTarget = false;
            }
        }
    }

    private void EnhanceTopLeftHUD()
    {
        Transform topLeft = GameObject.Find("TopLeft_HUD")?.transform;
        if (topLeft == null && levelText != null) topLeft = levelText.transform.parent;
        if (topLeft == null) return;

        var topRt = topLeft.GetComponent<RectTransform>();
        if (topRt != null)
        {
            topRt.anchorMin = new Vector2(0f, 1f);
            topRt.anchorMax = new Vector2(0f, 1f);
            topRt.pivot = new Vector2(0f, 1f);
            topRt.anchoredPosition = new Vector2(24f, -20f);
            topRt.sizeDelta = new Vector2(424f, 138f);
        }

        Transform cardTr = topLeft.Find("Panel_HudBackdrop");
        if (cardTr == null)
        {
            var cardGo = new GameObject("Panel_HudBackdrop", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(topLeft, false);
            cardGo.transform.SetAsFirstSibling();
            cardTr = cardGo.transform;
        }
        var cardRt = cardTr.GetComponent<RectTransform>();
        cardRt.anchorMin = Vector2.zero;
        cardRt.anchorMax = Vector2.one;
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;
        var cardImg = cardTr.GetComponent<Image>();
        cardImg.color = new Color(0.05f, 0.03f, 0.11f, 0.88f);
        cardImg.raycastTarget = false;
        var cardOutl = cardTr.GetComponent<Outline>() ?? cardTr.gameObject.AddComponent<Outline>();
        cardOutl.effectColor = new Color(0.56f, 0.28f, 0.92f, 0.90f);
        cardOutl.effectDistance = new Vector2(1.5f, -1.5f);

        if (portraitImage != null)
        {
            var prt = portraitImage.rectTransform;
            prt.anchorMin = new Vector2(0f, 1f);
            prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.anchoredPosition = new Vector2(12f, -12f);
            prt.sizeDelta = new Vector2(114f, 114f);
            portraitImage.color = Color.white;
            portraitImage.preserveAspect = true;
            var pOut = portraitImage.GetComponent<Outline>() ?? portraitImage.gameObject.AddComponent<Outline>();
            pOut.effectColor = new Color(0.68f, 0.36f, 1f, 0.95f);
            pOut.effectDistance = new Vector2(1.4f, -1.4f);
        }

        TMP_FontAsset sharpFont = GetSharpHudFont();
        var darkOutline = new Color32(10, 6, 18, 255);

        if (nameText != null)
        {
            var nrt = nameText.rectTransform;
            nrt.anchorMin = new Vector2(0f, 1f); nrt.anchorMax = new Vector2(0f, 1f);
            nrt.pivot = new Vector2(0f, 1f);
            nrt.anchoredPosition = new Vector2(138f, -10f);
            nrt.sizeDelta = new Vector2(162f, 26f);
            StyleHudText(nameText, sharpFont, 22f, TextAlignmentOptions.Left, Color.white, darkOutline, 0.22f);
        }

        if (levelText != null)
        {
            var lrt = levelText.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f); lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 1f);
            lrt.anchoredPosition = new Vector2(302f, -10f);
            lrt.sizeDelta = new Vector2(106f, 26f);
            StyleHudText(levelText, sharpFont, 20f, TextAlignmentOptions.Right, new Color(1f, 0.86f, 0.42f, 1f), darkOutline, 0.22f);
        }

        ConfigureSliderVisual(hpSlider, new Vector2(138f, -39f), new Vector2(270f, 22f),
            new Color(0.16f, 0.04f, 0.07f, 0.96f), new Color(0.90f, 0.20f, 0.26f, 1f), new Color(0.45f, 0.14f, 0.20f, 0.95f));
        if (hpText != null)
        {
            hpText.rectTransform.anchorMin = Vector2.zero; hpText.rectTransform.anchorMax = Vector2.one;
            hpText.rectTransform.offsetMin = Vector2.zero; hpText.rectTransform.offsetMax = Vector2.zero;
            StyleHudText(hpText, sharpFont, 14f, TextAlignmentOptions.Center, Color.white, darkOutline, 0.26f);
        }

        ConfigureSliderVisual(mpSlider, new Vector2(138f, -64f), new Vector2(270f, 19f),
            new Color(0.04f, 0.09f, 0.20f, 0.96f), new Color(0.14f, 0.64f, 0.98f, 1f), new Color(0.15f, 0.34f, 0.56f, 0.95f));
        if (mpText != null)
        {
            mpText.rectTransform.anchorMin = Vector2.zero; mpText.rectTransform.anchorMax = Vector2.one;
            mpText.rectTransform.offsetMin = Vector2.zero; mpText.rectTransform.offsetMax = Vector2.zero;
            StyleHudText(mpText, sharpFont, 13f, TextAlignmentOptions.Center, Color.white, darkOutline, 0.26f);
        }

        if (xpSlider == null)
        {
            Transform ex = topLeft.Find("Slider_XP");
            if (ex == null) ex = CreateHudSlider(topLeft, "Slider_XP", out xpText);
            xpSlider = ex.GetComponent<Slider>();
            if (xpText == null) xpText = ex.Find("Txt_XP")?.GetComponent<TextMeshProUGUI>();
        }
        ConfigureSliderVisual(xpSlider, new Vector2(138f, -86f), new Vector2(270f, 18f),
            new Color(0.11f, 0.06f, 0.18f, 0.96f), new Color(0.95f, 0.72f, 0.18f, 1f), new Color(0.55f, 0.40f, 0.16f, 0.95f));
        if (xpText != null)
        {
            xpText.rectTransform.anchorMin = Vector2.zero; xpText.rectTransform.anchorMax = Vector2.one;
            xpText.rectTransform.offsetMin = Vector2.zero; xpText.rectTransform.offsetMax = Vector2.zero;
            StyleHudText(xpText, sharpFont, 12.5f, TextAlignmentOptions.Center, Color.white, darkOutline, 0.26f);
        }

        Transform resRoot = topLeft.Find("Resonance_5Stars");
        if (resRoot != null)
        {
            var rrt = resRoot.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0f, 1f); rrt.anchorMax = new Vector2(0f, 1f);
            rrt.pivot = new Vector2(0f, 1f);
            rrt.anchoredPosition = new Vector2(138f, -108f);
            rrt.sizeDelta = new Vector2(270f, 22f);

            Transform lblTr = resRoot.Find("Txt_ResonanceLabel");
            if (lblTr == null)
            {
                var lGo = new GameObject("Txt_ResonanceLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                lGo.transform.SetParent(resRoot, false);
                lblTr = lGo.transform;
            }
            var lblRt = lblTr.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0.5f); lblRt.anchorMax = new Vector2(0f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.anchoredPosition = Vector2.zero;
            lblRt.sizeDelta = new Vector2(54f, 20f);
            var lblTmp = lblTr.GetComponent<TextMeshProUGUI>();
            StyleHudText(lblTmp, sharpFont, 11.5f, TextAlignmentOptions.Left,
                new Color(0.84f, 0.76f, 0.98f, 1f), darkOutline, 0.20f);
            lblTmp.text = "PASIF:";

            Sprite crystalSpr = GetOrCreateResonanceCrystalSprite();
            for (int i = 0; i < resonanceStarImages.Length; i++)
            {
                var img = resonanceStarImages[i];
                if (img == null) continue;
                img.sprite = crystalSpr;
                img.preserveAspect = true;
                img.raycastTarget = false;
                var srt = img.rectTransform;
                srt.anchorMin = new Vector2(0f, 0.5f); srt.anchorMax = new Vector2(0f, 0.5f);
                srt.pivot = new Vector2(0f, 0.5f);
                srt.anchoredPosition = new Vector2(56f + i * 25f, 0f);
                srt.sizeDelta = new Vector2(20f, 20f);
            }

            Transform stTr = resRoot.Find("Txt_ResonanceStatus");
            if (stTr == null)
            {
                var sGo = new GameObject("Txt_ResonanceStatus", typeof(RectTransform), typeof(TextMeshProUGUI));
                sGo.transform.SetParent(resRoot, false);
                stTr = sGo.transform;
            }
            var stRt = stTr.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(1f, 0.5f); stRt.anchorMax = new Vector2(1f, 0.5f);
            stRt.pivot = new Vector2(1f, 0.5f);
            stRt.anchoredPosition = Vector2.zero;
            stRt.sizeDelta = new Vector2(80f, 20f);
            resonanceStatusText = stTr.GetComponent<TextMeshProUGUI>();
            StyleHudText(resonanceStatusText, sharpFont, 12f, TextAlignmentOptions.Right,
                new Color(0.86f, 0.78f, 1f, 1f), darkOutline, 0.20f);
        }
    }

    private static Transform CreateHudSlider(Transform parent, string name, out TextMeshProUGUI outTxt)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Slider));
        root.transform.SetParent(parent, false);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(root.transform, false);
        var bgrt = bg.GetComponent<RectTransform>();
        bgrt.anchorMin = Vector2.zero; bgrt.anchorMax = Vector2.one;
        bgrt.offsetMin = Vector2.zero; bgrt.offsetMax = Vector2.zero;

        var fa = new GameObject("Fill Area", typeof(RectTransform));
        fa.transform.SetParent(root.transform, false);
        var fart = fa.GetComponent<RectTransform>();
        fart.anchorMin = Vector2.zero; fart.anchorMax = Vector2.one;
        fart.offsetMin = new Vector2(2f, 2f); fart.offsetMax = new Vector2(-2f, -2f);

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(fa.transform, false);
        var flrt = fill.GetComponent<RectTransform>();
        flrt.anchorMin = Vector2.zero; flrt.anchorMax = Vector2.one;
        flrt.offsetMin = Vector2.zero; flrt.offsetMax = Vector2.zero;

        var slider = root.GetComponent<Slider>();
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.fillRect = flrt;
        slider.wholeNumbers = true;

        var txtGo = new GameObject("Txt_XP", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(root.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        outTxt = txtGo.GetComponent<TextMeshProUGUI>();

        return root.transform;
    }

    private void EnsureMinimapPlayerMarker()
    {
        var mm = GameObject.Find("TopRight_Minimap");
        if (mm == null) return;
        minimapRect = mm.GetComponent<RectTransform>();
        if (minimapRect == null) return;

        Transform existing = minimapRect.Find("Img_MinimapPlayerDot");
        if (existing != null)
        {
            minimapDotRect = existing.GetComponent<RectTransform>();
            return;
        }

        var dotGo = new GameObject("Img_MinimapPlayerDot", typeof(RectTransform), typeof(Image));
        dotGo.transform.SetParent(minimapRect, false);
        minimapDotRect = dotGo.GetComponent<RectTransform>();
        minimapDotRect.anchorMin = new Vector2(0.5f, 0.5f);
        minimapDotRect.anchorMax = new Vector2(0.5f, 0.5f);
        minimapDotRect.sizeDelta = new Vector2(8f, 8f);

        var dotImg = dotGo.GetComponent<Image>();
        dotImg.sprite = auraGlowSprite != null ? auraGlowSprite : shadowSprite;
        dotImg.color = new Color(1f, 0.85f, 0.35f, 1f);
        dotImg.raycastTarget = false;
    }

    private void UpdateHUDValues()
    {
        int reqXp = GetRequiredXpForNextLevel();
        if (hpSlider != null) { hpSlider.maxValue = maxHealth; hpSlider.value = currentHealth; }
        if (hpText   != null) hpText.text  = $"HP  {currentHealth} / {maxHealth}";
        if (mpSlider != null) { mpSlider.maxValue = maxMana;   mpSlider.value = currentMana; }
        if (mpText   != null) mpText.text  = $"MP  {(int)currentMana} / {maxMana}";
        if (xpSlider != null) { xpSlider.maxValue = reqXp;     xpSlider.value = Mathf.Clamp(currentXp, 0, reqXp); }
        if (xpText   != null) xpText.text  = $"XP  {currentXp} / {reqXp}";
        if (levelText!= null) levelText.text = $"Lv. {playerLevel}";
        if (nameText != null) nameText.text  = characterName;

        if (minimapRect != null && minimapDotRect != null && playerObject != null)
        {
            float nx = Mathf.InverseLerp(mapMinX, mapMaxX, playerObject.transform.position.x);
            float ny = Mathf.InverseLerp(mapMinY, mapMaxY, playerObject.transform.position.y);
            // Sesuaikan dalam border frame 6px dari ui_minimap (340x90 -> inner ~94% x 84%)
            float rx = (nx - 0.5f) * minimapRect.rect.width * 0.93f;
            float ry = (ny - 0.5f) * minimapRect.rect.height * 0.84f;
            minimapDotRect.anchoredPosition = new Vector2(rx, ry);
        }
    }

    private void UpdateCooldowns()
    {
        float dt = Time.deltaTime;

        skill1Timer    = Mathf.Max(0, skill1Timer    - dt);
        skill2Timer    = Mathf.Max(0, skill2Timer    - dt);
        skill3Timer    = Mathf.Max(0, skill3Timer    - dt);

        SetCDOverlay(skill1CooldownOverlay,   skill1CooldownText,   skill1Timer,   skill1Cooldown, isSkill1Unlocked);
        SetCDOverlay(skill2CooldownOverlay,   skill2CooldownText,   skill2Timer,   skill2Cooldown, isSkill2Unlocked);
        SetCDOverlay(skill3CooldownOverlay,   skill3CooldownText,   skill3Timer,   skill3Cooldown, isSkill3Unlocked);
    }

    private void SetCDOverlay(Image overlay, TextMeshProUGUI label, float current, float max, bool isUnlocked = true)
    {
        if (!isUnlocked)
        {
            if (overlay != null)
            {
                overlay.enabled = true;
                overlay.fillAmount = 1f;
            }
            if (label != null)
                label.text = "TERKUNCI";
            return;
        }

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
    private Vector3 GetClampedCameraTarget(Vector3 playerPos)
    {
        float halfH = mainCamera != null && mainCamera.orthographic ? mainCamera.orthographicSize : 5.35f;
        float aspect = mainCamera != null ? mainCamera.aspect : (16f / 9f);
        float halfW = halfH * aspect;

        float minCamX = mapMinX + halfW;
        float maxCamX = mapMaxX - halfW;
        float minCamY = mapMinY + halfH;
        float maxCamY = mapMaxY - halfH;

        float tx = minCamX <= maxCamX
            ? Mathf.Clamp(playerPos.x, minCamX, maxCamX)
            : (mapMinX + mapMaxX) * 0.5f;
        float ty = minCamY <= maxCamY
            ? Mathf.Clamp(playerPos.y + 0.35f, minCamY, maxCamY)
            : (mapMinY + mapMaxY) * 0.5f;

        float z = mainCamera != null ? mainCamera.transform.position.z : -10f;
        return new Vector3(tx, ty, z);
    }

    private void UpdateCameraFollow()
    {
        if (mainCamera == null || playerObject == null) return;
        Vector3 focusPos = cutsceneCameraFocus.HasValue
            ? new Vector3(cutsceneCameraFocus.Value.x, cutsceneCameraFocus.Value.y, 0f)
            : playerObject.transform.position;
        Vector3 target = GetClampedCameraTarget(focusPos);
        float camLerp = 1f - Mathf.Exp(-(isCutsceneActive ? 3.8f : 8f) * Time.deltaTime);
        mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, target, camLerp);

        if (isCutsceneActive && cutsceneCameraOrthoSize.HasValue && mainCamera.orthographic)
        {
            float zoomLerp = 1f - Mathf.Exp(-2.8f * Time.deltaTime);
            mainCamera.orthographicSize = Mathf.Lerp(mainCamera.orthographicSize, cutsceneCameraOrthoSize.Value, zoomLerp);
        }
    }

    // =========================================================================
    // ENDING CUTSCENE CONTROL API
    // =========================================================================
    public void BeginEndingCutscene()
    {
        isCutsceneActive = true;
        isPaused = false;
        Time.timeScale = 1f;
        isInvincible = true;
        queuedAttack = false;
        isAttacking = false;
        isDashing = false;
        isCastingSkill = false;
        isWalking = false;
        walkToggle = false;
        moveInput = Vector2.zero;
        smoothVelocity = Vector2.zero;
        animVelocitySmooth = 0f;
        landAnimTimer = 0f;
        cutsceneSuspendProceduralVisuals = false;
        cutsceneCameraFocus = null;
        cutsceneCameraOrthoSize = null;

        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        CleanupJumpState();
        ResetProceduralLocomotionVisuals(true);

        if (playerRigidbody != null)
            playerRigidbody.velocity = Vector2.zero;

        if (btnAttack != null) btnAttack.interactable = false;
        if (btnSkill1 != null) btnSkill1.interactable = false;
        if (btnSkill2 != null) btnSkill2.interactable = false;
        if (btnSkill3 != null) btnSkill3.interactable = false;
    }

    public void SetCutsceneMove(Vector2 inputDir, float speedMul = 0.85f, bool ignoreCollisions = false)
    {
        if (!isCutsceneActive) return;

        moveInput = inputDir.sqrMagnitude > 0.0001f ? inputDir.normalized : Vector2.zero;
        cutsceneSpeedMultiplier = speedMul;

        if (playerBoxCollider != null)
            playerBoxCollider.enabled = !ignoreCollisions;
        if (playerRigidbody != null)
            playerRigidbody.WakeUp();

        if (moveInput.sqrMagnitude > 0.01f)
        {
            // Sesuaikan arah badan dengan arah vektor gerak aktual agar tidak pernah jalan mundur
            Vector2 faceDir = (smoothVelocity.sqrMagnitude > 0.09f && Vector2.Dot(smoothVelocity, moveInput) > 0f)
                ? smoothVelocity.normalized
                : moveInput;

            if (Mathf.Abs(faceDir.x) > 0.1f)
                facingDirection = faceDir.x > 0f ? 1 : -1;

            if (Mathf.Abs(faceDir.y) >= Mathf.Abs(faceDir.x) * 1.12f)
                lastMoveDir = new Vector2(0f, Mathf.Sign(faceDir.y));
            else if (Mathf.Abs(faceDir.x) >= Mathf.Abs(faceDir.y) * 1.12f)
                lastMoveDir = new Vector2(Mathf.Sign(faceDir.x), 0f);
            else
                UpdateCardinalFacing(faceDir.x, faceDir.y);

            if (animMoveDirSmooth.sqrMagnitude < 0.01f || Vector2.Dot(animMoveDirSmooth, lastMoveDir) < 0.35f)
                animMoveDirSmooth = lastMoveDir;

            aimDirection = faceDir;
        }
        else if (playerRigidbody != null && ignoreCollisions && speedMul <= 0.001f)
        {
            smoothVelocity = Vector2.zero;
            playerRigidbody.velocity = Vector2.zero;
        }
    }

    public void SetCutsceneFacing(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.001f) return;
        SetFacingFromDirection(dir);
        animMoveDirSmooth = lastMoveDir;
        aimDirection = lastMoveDir;
        if (playerAnimator != null)
        {
            playerAnimator.SetFloat("moveX", lastMoveDir.x);
            playerAnimator.SetFloat("moveY", lastMoveDir.y);
            playerAnimator.SetFloat("xVelocity", 0f);
        }
        if (playerSpriteRenderer != null)
        {
            bool usingVertical = Mathf.Abs(lastMoveDir.y) > 0.5f;
            playerSpriteRenderer.flipX = !usingVertical && lastMoveDir.x < 0f;
        }
    }

    public void SetCutsceneCamera(Vector2? focusWorldPos, float? targetOrthoSize = null)
    {
        cutsceneCameraFocus = focusWorldPos;
        cutsceneCameraOrthoSize = targetOrthoSize;
    }

    public void SuspendProceduralVisualsForCutscene(bool suspend)
    {
        cutsceneSuspendProceduralVisuals = suspend;
    }

    public void EndCutsceneControl()
    {
        isCutsceneActive = false;
        isInvincible = false;
        moveInput = Vector2.zero;
        smoothVelocity = Vector2.zero;
        cutsceneCameraFocus = null;
        cutsceneCameraOrthoSize = null;
        cutsceneSuspendProceduralVisuals = false;
        cutsceneSpeedMultiplier = 0.85f;

        if (playerBoxCollider != null)
            playerBoxCollider.enabled = true;
        if (playerRigidbody != null)
            playerRigidbody.velocity = Vector2.zero;

        ResetProceduralLocomotionVisuals(true);

        if (btnAttack != null) btnAttack.interactable = isBasicAttackUnlocked;
        if (btnSkill1 != null) btnSkill1.interactable = isSkill1Unlocked;
        if (btnSkill2 != null) btnSkill2.interactable = isSkill2Unlocked;
        if (btnSkill3 != null) btnSkill3.interactable = isSkill3Unlocked;
        RefreshSkillLockVisuals();
    }

    public void ApplyStoryProgressionLocks(bool basic, bool skill1, bool skill2, bool skill3)
    {
        isBasicAttackUnlocked = basic;
        isSkill1Unlocked = skill1;
        isSkill2Unlocked = skill2;
        isSkill3Unlocked = skill3;
        RefreshSkillLockVisuals();
    }

    public void UnlockSkillSlot(int slotIndex, string unlockBannerMessage = null)
    {
        if (slotIndex == 0) isBasicAttackUnlocked = true;
        else if (slotIndex == 1) { isSkill1Unlocked = true; skill1Timer = 0f; }
        else if (slotIndex == 2) { isSkill2Unlocked = true; skill2Timer = 0f; }
        else if (slotIndex == 3) { isSkill3Unlocked = true; skill3Timer = 0f; }

        RefreshSkillLockVisuals();
        if (playerObject != null)
        {
            Vector2 pPos = playerObject.transform.position;
            ShowZoneBurstFX(pPos);
            CameraShake(0.14f, 0.16f);
        }
        AudioClip unlockClip = Resources.Load<AudioClip>("Audio/star_2");
        if (unlockClip != null && audioSource != null)
            audioSource.PlayOneShot(unlockClip, 0.90f);

        if (!string.IsNullOrEmpty(unlockBannerMessage))
            ShowSkillBanner(unlockBannerMessage);
    }

    private void RefreshSkillLockVisuals()
    {
        SetButtonLockVisual(btnAttack, isBasicAttackUnlocked);
        SetButtonLockVisual(btnSkill1, isSkill1Unlocked);
        SetButtonLockVisual(btnSkill2, isSkill2Unlocked);
        SetButtonLockVisual(btnSkill3, isSkill3Unlocked);

        SetCDOverlay(skill1CooldownOverlay, skill1CooldownText, skill1Timer, skill1Cooldown, isSkill1Unlocked);
        SetCDOverlay(skill2CooldownOverlay, skill2CooldownText, skill2Timer, skill2Cooldown, isSkill2Unlocked);
        SetCDOverlay(skill3CooldownOverlay, skill3CooldownText, skill3Timer, skill3Cooldown, isSkill3Unlocked);
    }

    private static void SetButtonLockVisual(Button btn, bool unlocked)
    {
        if (btn == null) return;
        btn.interactable = unlocked;
        var img = btn.GetComponent<Image>();
        if (img != null)
            img.color = unlocked ? Color.white : new Color(0.32f, 0.28f, 0.44f, 0.80f);
        var iconChild = btn.transform.Find("Icon_Surge");
        if (iconChild != null)
        {
            var iconImg = iconChild.GetComponent<Image>();
            if (iconImg != null)
                iconImg.color = unlocked ? Color.white : new Color(0.35f, 0.30f, 0.45f, 0.65f);
        }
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
        SpawnCrescentVFX(origin, GetAimDirection());
    }

    private void SpawnCrescentVFX(Vector2 origin, Vector2 dir)
    {
        if (crescentSprite == null) return;
        Vector2 nDir = dir.sqrMagnitude > 0.001f ? dir.normalized : GetAimDirection();
        float ang = Mathf.Atan2(nDir.y, nDir.x) * Mathf.Rad2Deg;

        GameObject arc = new GameObject("VFX_Crescent");
        arc.transform.position = new Vector3(origin.x + nDir.x * 1.1f, origin.y + 0.55f + nDir.y * 1.1f, 0f);
        arc.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        SpriteRenderer sr = arc.AddComponent<SpriteRenderer>();
        sr.sprite = crescentSprite;
        sr.color = new Color(1f, 1f, 1f, 0.92f);
        sr.sortingOrder = PlayerSortOrder + 2;
        arc.transform.localScale = Vector3.one * 1.1f;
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
        ghost.transform.rotation = playerObject.transform.rotation;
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
        sr.sortingOrder = -290;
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
        sr.sortingOrder = PlayerSortOrder - 4;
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
            sr.sortingOrder = PlayerSortOrder - 1;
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
        sr.sortingOrder = PlayerSortOrder + 2;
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
        sr.sortingOrder = PlayerSortOrder + 2;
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
        sr.sortingOrder = PlayerSortOrder + 2;
        StartCoroutine(FadeAndDestroy(sr, 0.18f));
    }

    private void SpawnUpwardCrescentSlashVFX(Vector2 origin, Vector2 dir)
    {
        if (crescentSprite == null) return;
        Vector2 nDir = dir.sqrMagnitude > 0.001f ? dir.normalized : GetAimDirection();
        float baseAng = Mathf.Atan2(nDir.y, nDir.x) * Mathf.Rad2Deg;

        GameObject slash = new GameObject("VFX_Skill3UpwardCrescent");
        slash.transform.position = new Vector3(origin.x + nDir.x * 1.1f, origin.y + 0.55f + nDir.y * 1.1f, 0f);
        slash.transform.rotation = Quaternion.Euler(0f, 0f, baseAng + 35f);
        slash.transform.localScale = Vector3.one * 2.1f;
        SpriteRenderer sr = slash.AddComponent<SpriteRenderer>();
        sr.sprite = crescentSprite;
        sr.color = new Color(0.95f, 0.72f, 1f, 0.96f);
        sr.sortingOrder = PlayerSortOrder + 3;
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
            sr.sortingOrder = PlayerSortOrder + 1;
            StartCoroutine(ScaleAndDestroy(smoke, 0.28f));
            StartCoroutine(FadeAndDestroy(sr, 0.28f, true));
        }
    }

    private IEnumerator SpawnBladeLightningChargeVFX(Vector2 origin, Vector2 aimDir, float duration)
    {
        Vector2 nDir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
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
                                   + new Vector2(-nDir.x * 0.28f, 0.58f - nDir.y * 0.15f);
                Vector2 arcDir = Random.insideUnitCircle.normalized;
                if (arcDir.sqrMagnitude < 0.01f) arcDir = nDir;
                SpawnLightningTrailVFX(bladePos + arcDir * 0.25f, arcDir, false);
            }
            yield return null;
        }
    }

    private void SpawnScreenFillingPurpleExplosionVFX(Vector2 center, Vector2 dir)
    {
        Vector2 nDir = dir.sqrMagnitude > 0.001f ? dir.normalized : GetAimDirection();
        float ang = Mathf.Atan2(nDir.y, nDir.x) * Mathf.Rad2Deg;
        SpawnCrossFlareBurst("VFX_Skill3ScreenExplosion", center, nDir, 4.8f, 6.2f, 0.42f, true,
            ang, ang + 90f, ang + 34f, ang - 34f);

        SpawnPurpleShockwaveRing(center, 5.4f, 0.38f);

        if (crescentSprite != null)
        {
            foreach (float slashTilt in new float[] { 28f, -24f })
            {
                GameObject wave = new GameObject("VFX_Skill3ScreenSlash");
                wave.transform.position = new Vector3(center.x, center.y + 0.45f, 0f);
                wave.transform.rotation = Quaternion.Euler(0f, 0f, ang + slashTilt);
                wave.transform.localScale = Vector3.one * 4.4f;
                SpriteRenderer sr = wave.AddComponent<SpriteRenderer>();
                sr.sprite = crescentSprite;
                sr.color = new Color(0.95f, 0.72f, 1f, 0.96f);
                sr.sortingOrder = PlayerSortOrder + 4;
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
            sr.sortingOrder = PlayerSortOrder + 4;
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
                bsr.sortingOrder = PlayerSortOrder + 4;
                StartCoroutine(FadeAndDestroy(bsr, duration * 0.9f, unscaled));
            }
        }
    }

    private void SpawnSkill1CrossFlareVFX(Vector2 center, Vector2 dir)
    {
        float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        SpawnCrossFlareBurst("VFX_Skill1CrossFlare", center, dir, 2.25f, 3.0f, 0.24f, false, baseAng, baseAng + 90f);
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
        sr.sortingOrder = PlayerSortOrder + 2;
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
        if (bgmAudioSource != null)
            bgmAudioSource.volume = isPaused ? bgmVolume * 0.30f : bgmVolume;
    }

    // =========================================================================
    // AUDIO SFX & BGM (PLAYER PACK + FALLBACK)
    // =========================================================================
    private enum SFXType { Slash, Dash, DarkBind, ShadowBlitz, Ultimate, Hurt, Death }

    private void EnsureAudioSource()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (stepAudioSource == null)
        {
            stepAudioSource = gameObject.AddComponent<AudioSource>();
            stepAudioSource.playOnAwake = false;
        }
        if (skillAudioSource == null)
        {
            skillAudioSource = gameObject.AddComponent<AudioSource>();
            skillAudioSource.playOnAwake = false;
        }
        if (bgmAudioSource == null)
        {
            bgmAudioSource = gameObject.AddComponent<AudioSource>();
            bgmAudioSource.playOnAwake = false;
            bgmAudioSource.loop = true;
        }
    }

    private void LoadPlayerAudioClips()
    {
        clipBgmLoop = Resources.Load<AudioClip>("PlayerAudio/bgm_dark_ambient_loop");

        walkStepClips = new AudioClip[]
        {
            Resources.Load<AudioClip>("PlayerAudio/walk_step_1"),
            Resources.Load<AudioClip>("PlayerAudio/walk_step_2"),
            Resources.Load<AudioClip>("PlayerAudio/walk_step_3")
        };
        runStepClips = new AudioClip[]
        {
            Resources.Load<AudioClip>("PlayerAudio/run_step_1"),
            Resources.Load<AudioClip>("PlayerAudio/run_step_2"),
            Resources.Load<AudioClip>("PlayerAudio/run_step_3")
        };

        clipJump     = Resources.Load<AudioClip>("PlayerAudio/jump");
        clipFall     = Resources.Load<AudioClip>("PlayerAudio/fall");
        clipLand     = Resources.Load<AudioClip>("PlayerAudio/land");
        clipLandHard = Resources.Load<AudioClip>("PlayerAudio/land_hard");
        clipDash     = Resources.Load<AudioClip>("PlayerAudio/dash");

        clipAttack1   = Resources.Load<AudioClip>("PlayerAudio/attack_1");
        clipAttack2   = Resources.Load<AudioClip>("PlayerAudio/attack_2");
        clipAttack3   = Resources.Load<AudioClip>("PlayerAudio/attack_3");
        clipAttackHit = Resources.Load<AudioClip>("PlayerAudio/attack_hit");

        clipSkillNeon       = Resources.Load<AudioClip>("PlayerAudio/skill_1_tebasan_neon");
        clipSkillShadowDash = Resources.Load<AudioClip>("PlayerAudio/skill_2_dash_bayangan");
        clipSkillVoid       = Resources.Load<AudioClip>("PlayerAudio/skill_3_sihir_void");
        clipSkillEnergy     = Resources.Load<AudioClip>("PlayerAudio/skill_4_serangan_energi");
    }

    private void StartBackgroundMusic()
    {
        if (bgmAudioSource == null || clipBgmLoop == null) return;
        bgmAudioSource.clip = clipBgmLoop;
        bgmAudioSource.loop = true;
        bgmAudioSource.volume = bgmVolume;
        bgmAudioSource.pitch = 1f;
        if (!bgmAudioSource.isPlaying)
            bgmAudioSource.Play();
    }

    private void UpdateFootsteps()
    {
        if (playerObject == null || !IsInFreeLocomotion)
        {
            if (isAttacking || isDashing || isCastingSkill || isJumpingPreview)
                juiceState.ClearStrideAndTriggers();
            return;
        }

        bool walking = isCutsceneActive ? (cutsceneSpeedMultiplier < 0.65f) : (isWalking || walkToggle);
        Vector2 footPos = (Vector2)playerObject.transform.position + new Vector2(0f, 0.04f);

        LocomotionJuiceUtility.StepStrideAndDust(
            ref juiceState,
            this,
            footPos,
            moveInput,
            smoothVelocity,
            moveSpeed,
            walkSpeedMultiplier,
            walking,
            dustBurstCooldown,
            PlayerSortOrder,
            PlayRandomFootstep);
    }

    private void PlayRandomFootstep(bool walking)
    {
        if (stepAudioSource == null) return;
        AudioClip[] pool = walking ? walkStepClips : runStepClips;
        if (pool == null || pool.Length == 0) return;

        int prev = walking ? lastWalkStepIdx : lastRunStepIdx;
        int idx = Random.Range(0, pool.Length);
        if (pool.Length > 1 && idx == prev)
            idx = (idx + Random.Range(1, pool.Length)) % pool.Length;

        if (walking) lastWalkStepIdx = idx;
        else lastRunStepIdx = idx;

        AudioClip clip = pool[idx];
        if (clip == null) return;

        stepAudioSource.pitch = Random.Range(0.95f, 1.05f);
        stepAudioSource.PlayOneShot(clip, footstepVolume * (walking ? 0.85f : 1.0f));
    }

    private void PlayStepClip(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
    {
        if (stepAudioSource == null || clip == null) return;
        stepAudioSource.pitch = pitch;
        stepAudioSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    private void PlayCombatClip(AudioClip clip, float volumeScale = 1f, float pitchMin = 1f, float pitchMax = 1f)
    {
        if (audioSource == null || clip == null) return;
        audioSource.pitch = (Mathf.Approximately(pitchMin, pitchMax)) ? pitchMin : Random.Range(pitchMin, pitchMax);
        audioSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    private void PlayCombatAttackClip(int step)
    {
        AudioClip clip = step == 1 ? clipAttack1 : step == 2 ? clipAttack2 : clipAttack3;
        if (clip != null)
            PlayCombatClip(clip, step == 3 ? 1.0f : 0.90f, 0.95f, 1.05f);
        else
            PlaySFX(SFXType.Slash);
    }

    private void PlayAttackHitSFX(float volumeScale = 0.92f)
    {
        if (clipAttackHit != null)
            PlayCombatClip(clipAttackHit, volumeScale, 0.96f, 1.04f);
    }

    private void PlaySkillClip(AudioClip clip, float volumeScale = 1f, float startOffsetSec = 0f)
    {
        if (skillAudioSource == null || clip == null) return;
        skillAudioSource.Stop();
        skillAudioSource.clip = clip;
        skillAudioSource.pitch = 1f;
        skillAudioSource.volume = sfxVolume * volumeScale;
        skillAudioSource.time = Mathf.Clamp(startOffsetSec, 0f, Mathf.Max(0f, clip.length - 0.02f));
        skillAudioSource.Play();
    }

    private void PlaySFX(SFXType type)
    {
        if (audioSource == null) return;
        // Gunakan paket audio player jika tersedia sebelum jatuh ke procedural fallback
        if (type == SFXType.Slash && clipAttack1 != null) { PlayCombatClip(clipAttack1, 0.9f, 0.95f, 1.05f); return; }
        if (type == SFXType.Dash  && clipDash != null)    { PlayCombatClip(clipDash, 0.9f, 0.96f, 1.04f);    return; }
        if (type == SFXType.DarkBind && clipSkillVoid != null) { PlaySkillClip(clipSkillVoid, 0.9f, 0.48f);  return; }
        if (type == SFXType.ShadowBlitz && clipSkillEnergy != null) { PlaySkillClip(clipSkillEnergy, 0.95f, 0f); return; }
        if (type == SFXType.Ultimate && clipSkillEnergy != null) { PlaySkillClip(clipSkillEnergy, 1.0f, 0.50f); return; }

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

    private void OnDrawGizmosSelected()
    {
        if (playerObject == null) return;
        Vector2 dir = LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDirection);
        LocomotionJuiceUtility.DrawLongSwordHitboxGizmo(
            playerObject.transform.position, dir, longSwordForwardOffset, attackRange, longSwordWidth, false);
    }
#endif
}
