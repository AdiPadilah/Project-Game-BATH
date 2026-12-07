using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Player : Entity
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f; // Kecepatan gerak
    [SerializeField] private float moveAcceleration = 13.5f;
    [SerializeField] private float moveDeceleration = 11.5f;
    [SerializeField] private float turnaroundAcceleration = 22.0f;
    [SerializeField] private float maxLeanAngle = 7.5f;
    [SerializeField] private float strideBobScaleY = 0.055f;
    [SerializeField] private float strideBobScaleX = 0.032f;
    [SerializeField] private float squashSpringRate = 16.0f;
    [SerializeField] private float jumpForce = 12f; // Kekuatan lompat

    [Header("Dash")]
    [SerializeField] private float dashSpeed = 16f; // Kecepatan dash
    [SerializeField] private float dashDuration = 0.25f; // Durasi dash (detik)
    [SerializeField] private float dashCooldown = 0.5f; // Cooldown antar dash
    [SerializeField] private AudioClip dashSound; // Efek suara dash
    private bool isDashing = false;
    private float lastDashTime = -999f;

    [Header("Attack & Combo")]
    [SerializeField] private float attackCooldown = 0.35f;
    [SerializeField] private float comboWindowTime = 0.6f; // Jendela waktu untuk tekan tombol combo berikutnya
    [SerializeField] private GameObject swordGlowEffect; // Slot jika ada object glow manual
    [SerializeField] private Color swordGlowColor = new Color(1f, 0.85f, 0.2f, 1f); // Warna emas bersinar

    [Header("Combo Audio")]
    // Tidak ada field tambahan — kombo pakai hitSounds yang sama dengan basic attack

    private float lastAttackTime = -999f;
    private float lastAttackEndTime = -999f;
    private int currentComboStep = 0; // 0=none, 1=atk1, 2=atk2, 3=atk3, 4=combo finisher
    private bool isAttacking = false;
    private bool comboQueued = false;
    private bool hasHitEnemyInCombo = false; // HARUS kena musuh agar bisa masuk combo finisher!
    private HashSet<Entity> hitEntitiesInCurrentAttack = new HashSet<Entity>();
    private Light dynamicSwordLight;

    [Header("Long Sword Hitbox")]
    [SerializeField] private float attackRange = 3.2f;
    [SerializeField] private float longSwordForwardOffset = 1.75f;
    [SerializeField] private float longSwordWidth = 1.95f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] hitSounds;
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip deathSound; // Slot untuk suara mati player
    [SerializeField] private bool usePlayerAudioPack = true;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.90f;
    [Range(0f, 1f)] [SerializeField] private float footstepVolume = 0.70f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.45f;

    private AudioSource sfxSource;
    private AudioSource stepSource;
    private AudioSource bgmSource;
    private AudioClip[] packWalkSteps;
    private AudioClip[] packRunSteps;
    private AudioClip packJump;
    private AudioClip packFall;
    private AudioClip packLand;
    private AudioClip packLandHard;
    private AudioClip packDash;
    private AudioClip packAttack1;
    private AudioClip packAttack2;
    private AudioClip packAttack3;
    private AudioClip packAttackHit;
    private AudioClip packBgmLoop;
    private int lastStepIdx = -1;
    private bool fallSoundPlayed = false;
    private float peakFallSpeed = 0f;

    [Header("UI")]
    [SerializeField] private Slider healthSlider;

    [Header("Mana / Skill Energy")]
    [SerializeField] private int maxMana = 100;
    [SerializeField] private int currentMana = 100;

    public int GetCurrentMana() => currentMana;
    public int GetMaxMana() => maxMana;
    public void UseMana(int amount) { currentMana = Mathf.Clamp(currentMana - amount, 0, maxMana); }
    public void RestoreMana(int amount) { currentMana = Mathf.Clamp(currentMana + amount, 0, maxMana); }
    public LayerMask GetEnemyLayer() => enemyLayer;

    public float waktuMain = 0f;
    public bool sudahMenang = false;

    private float xInput;
    private float yInput;
    // Simpan arah terakhir untuk animasi (dinormalisasi)
    private Vector2 lastMoveDir = Vector2.right;
    private Vector2 aimDirection = Vector2.right;
    private Vector2 currentAttackDir = Vector2.right;
    private Vector2 lastDiagonalAim = Vector2.zero;
    private float lastDiagonalTime = -10f;
    private bool isDead = false;
    private bool wasGrounded;
    private float manaRegenTimer = 0f;

    private Vector2 smoothVelocity;
    private float animVelocitySmooth = 0f;
    private Vector2 animMoveDirSmooth = Vector2.right;
    private LocomotionJuiceState juiceState;
    private Vector3 baseTransformScale = Vector3.one;

    protected override void Awake()
    {
        base.Awake();
        baseTransformScale = new Vector3(
            Mathf.Max(0.01f, Mathf.Abs(transform.localScale.x)),
            Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y)),
            transform.localScale.z);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        stepSource = gameObject.AddComponent<AudioSource>();
        stepSource.playOnAwake = false;

        LoadPlayerAudioPack();

        if (entityAttackPoint == null)
        {
            Transform ap = transform.Find("AttackPoint");
            if (ap == null)
            {
                GameObject apGO = new GameObject("AttackPoint");
                apGO.transform.SetParent(transform, false);
                apGO.transform.localPosition = new Vector3(1.4f, -0.3f, 0f);
                ap = apGO.transform;
            }
            entityAttackPoint = ap;
        }

        if (enemyLayer.value == 0) enemyLayer = LayerMask.GetMask("Enemy");
        if (whatIsGround.value == 0) whatIsGround = LayerMask.GetMask("Ground");
        if (whatIsTarget.value == 0) whatIsTarget = LayerMask.GetMask("Enemy");

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        // Inisialisasi cahaya pedang emas dinamis untuk efek kombo
        if (entityAttackPoint != null)
        {
            GameObject lightObj = new GameObject("SwordGlowLight");
            lightObj.transform.SetParent(entityAttackPoint, false);
            dynamicSwordLight = lightObj.AddComponent<Light>();
            dynamicSwordLight.type = LightType.Point;
            dynamicSwordLight.color = swordGlowColor;
            dynamicSwordLight.range = 4f;
            dynamicSwordLight.intensity = 2.5f;
            dynamicSwordLight.enabled = false;
        }

        // Tidak ada auto-load tambahan — hitSounds diisi dari Inspector
    }

    protected virtual void Start()
    {
        if (GetComponent<PlayerSkills>() == null)
        {
            gameObject.AddComponent<PlayerSkills>();
        }
        TryStartFallbackBGM();
    }

    private void LoadPlayerAudioPack()
    {
        if (!usePlayerAudioPack) return;

        packWalkSteps = new AudioClip[]
        {
            Resources.Load<AudioClip>("PlayerAudio/walk_step_1"),
            Resources.Load<AudioClip>("PlayerAudio/walk_step_2"),
            Resources.Load<AudioClip>("PlayerAudio/walk_step_3")
        };
        packRunSteps = new AudioClip[]
        {
            Resources.Load<AudioClip>("PlayerAudio/run_step_1"),
            Resources.Load<AudioClip>("PlayerAudio/run_step_2"),
            Resources.Load<AudioClip>("PlayerAudio/run_step_3")
        };
        packJump      = Resources.Load<AudioClip>("PlayerAudio/jump");
        packFall      = Resources.Load<AudioClip>("PlayerAudio/fall");
        packLand      = Resources.Load<AudioClip>("PlayerAudio/land");
        packLandHard  = Resources.Load<AudioClip>("PlayerAudio/land_hard");
        packDash      = Resources.Load<AudioClip>("PlayerAudio/dash");
        packAttack1   = Resources.Load<AudioClip>("PlayerAudio/attack_1");
        packAttack2   = Resources.Load<AudioClip>("PlayerAudio/attack_2");
        packAttack3   = Resources.Load<AudioClip>("PlayerAudio/attack_3");
        packAttackHit = Resources.Load<AudioClip>("PlayerAudio/attack_hit");
        packBgmLoop   = Resources.Load<AudioClip>("PlayerAudio/bgm_dark_ambient_loop");
    }

    private void TryStartFallbackBGM()
    {
        if (!usePlayerAudioPack || packBgmLoop == null) return;
        foreach (var src in FindObjectsOfType<AudioSource>())
        {
            if (src != null && src != sfxSource && src != stepSource && src.clip != null && (src.isPlaying || src.playOnAwake))
                return;
        }
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.clip = packBgmLoop;
        bgmSource.loop = true;
        bgmSource.volume = bgmVolume;
        bgmSource.Play();
    }

    public void PlayHitConfirmSound(float volumeScale = 0.92f)
    {
        if (sfxSource == null || packAttackHit == null) return;
        sfxSource.pitch = Random.Range(0.96f, 1.04f);
        sfxSource.PlayOneShot(packAttackHit, sfxVolume * volumeScale);
    }

    public Vector2 GetAimDirection()
    {
        if (aimDirection.sqrMagnitude > 0.001f)
            return aimDirection.normalized;
        if (lastMoveDir.sqrMagnitude > 0.001f)
            return lastMoveDir.normalized;
        return facingRight ? Vector2.right : Vector2.left;
    }

    public Vector2 GetCardinalAttackDirection()
    {
        Vector2 rawInput = new Vector2(xInput, yInput);
        if (rawInput.sqrMagnitude > 0.01f)
            return LocomotionJuiceUtility.SnapToCardinal4(rawInput, lastMoveDir, facingDir);
        return LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDir);
    }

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
            if (Time.time - lastDiagonalTime > 0.09f)
                aimDirection = new Vector2(h, v).normalized;
            else
                aimDirection = lastDiagonalAim;
        }
    }

    protected override void Update()
    {
        // Berhenti jika sudah mati atau game over
        if (isDead || (UI.instance != null && UI.instance.isGameOver))
            return;

        if (!sudahMenang)
        {
            waktuMain += Time.deltaTime;
        }

        // Regenerasi mana pasif (3 MP per detik)
        manaRegenTimer += Time.deltaTime;
        if (manaRegenTimer >= 1f)
        {
            manaRegenTimer = 0f;
            RestoreMana(3);
        }

        HandleInput();
        HandleJumpFallSound();
        UpdateFootsteps();
        base.Update();
    }

    private void HandleInput()
    {
        // Gerakan 4 arah: Arrow Keys semua arah
        float rawH = 0f;
        float rawV = 0f;
        if (Input.GetKey(KeyCode.RightArrow)) rawH += 1f;
        if (Input.GetKey(KeyCode.LeftArrow))  rawH -= 1f;
        if (Input.GetKey(KeyCode.UpArrow))    rawV += 1f;
        if (Input.GetKey(KeyCode.DownArrow))  rawV -= 1f;
        xInput = rawH;
        yInput = rawV;

        // Simpan arah terakhir untuk animasi (jangan reset ke zero)
        if (rawH != 0f || rawV != 0f)
        {
            // Snap ke 4 arah dominan (hindari diagonal)
            if (Mathf.Abs(rawH) >= Mathf.Abs(rawV))
                lastMoveDir = new Vector2(Mathf.Sign(rawH), 0f);
            else
                lastMoveDir = new Vector2(0f, Mathf.Sign(rawV));
        }

        UpdateAimFromInput(rawH, rawV);

        // Deteksi Dash: D key + arah (mendukung bidikan 360° jika tidak menahan panah)
        bool dDown = Input.GetKeyDown(KeyCode.D);
        bool dHeld = Input.GetKey(KeyCode.D);
        bool rightDown = Input.GetKeyDown(KeyCode.RightArrow);
        bool leftDown  = Input.GetKeyDown(KeyCode.LeftArrow);
        bool rightHeld = Input.GetKey(KeyCode.RightArrow);
        bool leftHeld  = Input.GetKey(KeyCode.LeftArrow);

        bool triggerDash = false;
        Vector2 dashVec = Vector2.zero;

        if (dDown)
        {
            triggerDash = true;
            if (rightHeld || leftHeld || Mathf.Abs(yInput) > 0.1f)
                dashVec = new Vector2(rightHeld ? 1f : (leftHeld ? -1f : 0f), yInput).normalized;
            else
                dashVec = GetAimDirection();
        }
        else if (dHeld)
        {
            if (rightDown)
            {
                triggerDash = true;
                dashVec = new Vector2(1f, yInput).normalized;
            }
            else if (leftDown)
            {
                triggerDash = true;
                dashVec = new Vector2(-1f, yInput).normalized;
            }
        }

        if (triggerDash && !isDashing && Time.time >= lastDashTime + dashCooldown)
        {
            StartCoroutine(DashRoutine(dashVec));
            return;
        }

        if (isDashing) return;

        // Lompat menggunakan Space
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
            PlayJumpSound();
        }

        // Serang menggunakan X (pindah dari UpArrow karena UpArrow sekarang untuk gerak)
        if (Input.GetKeyDown(KeyCode.X))
        {
            TryAttack();
        }
    }

    private void HandleJumpFallSound()
    {
        if (isDashing)
        {
            wasGrounded = isGrounded;
            fallSoundPlayed = false;
            peakFallSpeed = 0f;
            return;
        }

        if (!isGrounded && rb != null)
        {
            if (rb.velocity.y < peakFallSpeed)
                peakFallSpeed = rb.velocity.y;

            if (!fallSoundPlayed && rb.velocity.y < -0.6f)
            {
                fallSoundPlayed = true;
                AudioClip fClip = (usePlayerAudioPack && packFall != null) ? packFall : jumpSound;
                if (stepSource != null && fClip != null)
                {
                    stepSource.pitch = 1f;
                    stepSource.PlayOneShot(fClip, sfxVolume * 0.78f);
                }
            }
        }

        // Saat baru mendarat: pilih land atau land_hard berdasarkan kecepatan jatuh
        if (!wasGrounded && isGrounded)
        {
            bool hardLanding = peakFallSpeed < -9.5f;
            AudioClip landClip = (usePlayerAudioPack && hardLanding && packLandHard != null)
                ? packLandHard
                : (usePlayerAudioPack && packLand != null ? packLand : null);
            if (stepSource != null && landClip != null)
            {
                stepSource.Stop();
                stepSource.pitch = Random.Range(0.96f, 1.04f);
                stepSource.PlayOneShot(landClip, sfxVolume * (hardLanding ? 0.95f : 0.80f));
            }
            fallSoundPlayed = false;
            peakFallSpeed = 0f;
        }

        wasGrounded = isGrounded;
    }

    private void UpdateFootsteps()
    {
        if (isDead || isAttacking || isDashing || !isGrounded)
        {
            juiceState.ClearStrideAndTriggers();
            return;
        }

        Vector2 rawInput = new Vector2(xInput, yInput);
        int dustOrder = sr != null ? sr.sortingOrder : 0;
        Vector2 footPos = (Vector2)transform.position + new Vector2(0f, 0.04f);

        LocomotionJuiceUtility.StepStrideAndDust(
            ref juiceState,
            this,
            footPos,
            rawInput,
            smoothVelocity,
            moveSpeed,
            0.55f,
            false,
            0.14f,
            dustOrder,
            PlayPackFootstep);
    }

    private void PlayPackFootstep(bool walking)
    {
        if (!usePlayerAudioPack || stepSource == null) return;
        AudioClip[] pool = walking ? packWalkSteps : packRunSteps;
        if (pool == null || pool.Length == 0) return;

        int idx = Random.Range(0, pool.Length);
        if (pool.Length > 1 && idx == lastStepIdx)
            idx = (idx + 1) % pool.Length;
        lastStepIdx = idx;
        if (pool[idx] != null)
        {
            stepSource.pitch = Random.Range(0.95f, 1.05f);
            stepSource.PlayOneShot(pool[idx], footstepVolume);
        }
    }

    private void PlayJumpSound()
    {
        AudioClip clip = (usePlayerAudioPack && packJump != null) ? packJump : jumpSound;
        AudioSource targetSrc = stepSource != null ? stepSource : audioSource;
        if (targetSrc != null && clip != null)
        {
            targetSrc.pitch = Random.Range(0.96f, 1.04f);
            targetSrc.PlayOneShot(clip, sfxVolume * 0.85f);
        }
    }

    public void TryAttack()
    {
        if (isDashing || isDead) return;

        // Jika sedang dalam animasi serangan, antrikan input serangan berikutnya
        if (isAttacking)
        {
            comboQueued = true;
            return;
        }

        // Cek apakah combo chain masih aktif (dalam window waktu setelah serangan sebelumnya)
        if (Time.time <= lastAttackEndTime + comboWindowTime && currentComboStep > 0)
        {
            AdvanceCombo();
        }
        else
        {
            // Reset ke Serangan 1 (Vertikal)
            if (Time.time >= lastAttackTime + attackCooldown)
            {
                currentComboStep = 0;
                hasHitEnemyInCombo = false;
                AdvanceCombo();
            }
        }
    }

    private void AdvanceCombo()
    {
        if (currentComboStep == 0)
        {
            // Step 1: Tebas Vertikal
            currentComboStep = 1;
            hasHitEnemyInCombo = false; // Reset deteksi hit saat mulai rantai baru
            StartCoroutine(ExecuteAttackRoutine(1, "attack1", 0.40f));
        }
        else if (currentComboStep == 1)
        {
            // Step 2: Tebas Kiri
            currentComboStep = 2;
            StartCoroutine(ExecuteAttackRoutine(2, "attack2", 0.40f));
        }
        else if (currentComboStep == 2)
        {
            // Step 3: Tebas Kanan
            currentComboStep = 3;
            StartCoroutine(ExecuteAttackRoutine(3, "attack3", 0.40f));
        }
        else if (currentComboStep == 3)
        {
            // Step 4: Combo Finisher?
            // HANYA BISA KELUAR JIKA SERANGAN SEBELUMNYA KENA MUSUH!
            if (hasHitEnemyInCombo)
            {
                currentComboStep = 4;
                StartCoroutine(ExecuteAttackRoutine(4, "attackCombo", 0.85f));
            }
            else
            {
                // Tidak kena musuh: tidak bisa masuk combo finisher, kembali ke Step 1
                currentComboStep = 1;
                hasHitEnemyInCombo = false;
                StartCoroutine(ExecuteAttackRoutine(1, "attack1", 0.40f));
            }
        }
        else
        {
            // Selesai step 4, kembali ke step 1
            currentComboStep = 1;
            hasHitEnemyInCombo = false;
            StartCoroutine(ExecuteAttackRoutine(1, "attack1", 0.40f));
        }
    }

    private IEnumerator ExecuteAttackRoutine(int step, string triggerName, float duration)
    {
        isAttacking = true;
        comboQueued = false;
        hitEntitiesInCurrentAttack.Clear();
        lastAttackTime = Time.time;

        currentAttackDir = GetCardinalAttackDirection();
        lastMoveDir = currentAttackDir;
        if (Mathf.Abs(currentAttackDir.x) > 0.5f)
        {
            if (currentAttackDir.x > 0f && !facingRight) Flip();
            else if (currentAttackDir.x < 0f && facingRight) Flip();
        }
        bool isFinisher = (step >= 3);
        LocomotionJuiceUtility.ComputeLongSwordAttackFrame(
            transform.position, currentAttackDir, longSwordForwardOffset, attackRange, longSwordWidth, isFinisher,
            out Vector2 apPos, out _, out float apAng);
        LocomotionJuiceUtility.UpdateAttackPointTransform(entityAttackPoint, apPos, apAng);

        // Berhenti bergerak saat mulai menebas (tidak bisa menyerang sambil lari)
        if (rb != null)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        if (anim != null)
        {
            anim.SetFloat("moveX", currentAttackDir.x);
            anim.SetFloat("moveY", currentAttackDir.y);
            anim.ResetTrigger("attack1");
            anim.ResetTrigger("attack2");
            anim.ResetTrigger("attack3");
            anim.ResetTrigger("attackCombo");
            anim.SetTrigger(triggerName);
        }

        PlayAttackSoundForStep(step);

        // Jika Step 4 (Combo Finisher): AKTIFKAN EFEK PEDANG MENYALA EMAS!
        if (step == 4)
        {
            SetSwordGlow(true);
        }

        float impactTriggerTime = Mathf.Min(0.15f, duration * 0.45f);
        bool triggeredSwing = false;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (!triggeredSwing && elapsed >= impactTriggerTime)
            {
                triggeredSwing = true;
                LocomotionJuiceUtility.SpawnLongSwordSlashVFX(
                    this, null, transform.position, currentAttackDir, step, longSwordForwardOffset, attackRange,
                    sr != null ? sr.sortingOrder : 0);
                DamageTargets();
            }
            yield return null;
        }

        // Matikan efek pedang menyala setelah combo finisher selesai
        if (step == 4)
        {
            SetSwordGlow(false);
            currentComboStep = 0;
            hasHitEnemyInCombo = false;
        }

        lastAttackEndTime = Time.time;
        isAttacking = false;

        // Jika pemain menekan tombol saat animasi masih berlangsung, langsung jalankan combo berikutnya!
        if (comboQueued && !isDead && !isDashing && currentComboStep > 0)
        {
            comboQueued = false;
            AdvanceCombo();
        }
    }

    private void SetSwordGlow(bool active)
    {
        if (dynamicSwordLight != null)
        {
            dynamicSwordLight.enabled = active;
        }
        if (swordGlowEffect != null)
        {
            swordGlowEffect.SetActive(active);
        }
        if (sr != null)
        {
            sr.color = active ? new Color(1.2f, 1.1f, 0.6f, 1f) : Color.white;
        }
    }

    private void PlayAttackSoundForStep(int step)
    {
        AudioSource targetSrc = sfxSource != null ? sfxSource : audioSource;
        if (targetSrc == null) return;

        if (usePlayerAudioPack)
        {
            AudioClip packClip = step == 1 ? packAttack1 : step == 2 ? packAttack2 : packAttack3;
            if (packClip != null)
            {
                targetSrc.pitch = Random.Range(0.95f, 1.05f);
                targetSrc.PlayOneShot(packClip, sfxVolume * (step >= 3 ? 1.0f : 0.90f));
                return;
            }
        }

        if (hitSounds == null || hitSounds.Length == 0) return;
        AudioClip clip = hitSounds[Random.Range(0, hitSounds.Length)];

        if (step == 4)
        {
            targetSrc.pitch = Random.Range(1.3f, 1.5f);
            targetSrc.PlayOneShot(clip, 1f);

            AudioClip clip2 = hitSounds[Random.Range(0, hitSounds.Length)];
            targetSrc.pitch = Random.Range(1.4f, 1.6f);
            targetSrc.PlayOneShot(clip2, 0.75f);
        }
        else
        {
            float pitch = step == 1 ? 1.0f : (step == 2 ? 1.15f : 0.90f);
            targetSrc.pitch = pitch * Random.Range(0.95f, 1.05f);
            targetSrc.PlayOneShot(clip, Random.Range(0.85f, 0.95f));
        }
    }

    public override void DamageTargets()
    {
        if (UI.instance != null && UI.instance.isGameOver) return;

        bool isFinisher = currentComboStep >= 3;
        LocomotionJuiceUtility.ComputeLongSwordAttackFrame(
            transform.position, currentAttackDir, longSwordForwardOffset, attackRange, longSwordWidth, isFinisher,
            out Vector2 hitCenter, out Vector2 boxSize, out float angleDeg);
        LocomotionJuiceUtility.UpdateAttackPointTransform(entityAttackPoint, hitCenter, angleDeg);

        Collider2D[] targets = Physics2D.OverlapBoxAll(hitCenter, boxSize, angleDeg, enemyLayer);
        foreach (Collider2D target in targets)
        {
            Entity enemy = target.GetComponent<Entity>();
            if (enemy != null && enemy != this)
            {
                // Cegah multi-hit ganda pada musuh yang sama dalam satu ayunan serangan
                if (hitEntitiesInCurrentAttack.Contains(enemy))
                    continue;
                hitEntitiesInCurrentAttack.Add(enemy);

                // Musuh kena! Kunci terbuka untuk combo finisher!
                hasHitEnemyInCombo = true;

                // Tambah Mana saat tebasan berhasil mengenai musuh (+8 MP)
                RestoreMana(8);

                // Player: 20 damage per hit (step 1-3), combo finisher 30 damage (step 4)
                int damage = 20;
                if (currentComboStep == 1) damage = 20;
                else if (currentComboStep == 2) damage = 20;
                else if (currentComboStep == 3) damage = 20;
                else if (currentComboStep == 4)
                {
                    damage = 30;
                    // Suara combo finisher saat kena — pakai hitSounds dengan pitch rendah (berat)
                    if (audioSource != null && hitSounds != null && hitSounds.Length > 0)
                    {
                        float orig = audioSource.pitch;
                        audioSource.pitch = Random.Range(0.75f, 0.88f); // rendah = berat/impact
                        audioSource.PlayOneShot(hitSounds[Random.Range(0, hitSounds.Length)], 1.1f);
                        audioSource.pitch = orig;
                    }
                }

                // Efek stun/knockback HANYA diberikan jika serangan berupa combo finisher (step 4)
                bool applyStun = (currentComboStep == 4);
                enemy.TakeDamage(damage, applyStun);
                PlayHitConfirmSound(currentComboStep >= 3 ? 1.0f : 0.90f);
            }
        }
    }

    protected override void HandleMovement()
    {
        if (!canMove || isDead || isDashing || rb == null) return;

        // Player tidak boleh bergerak saat sedang menyerang
        if (isAttacking)
        {
            smoothVelocity = Vector2.zero;
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        Vector2 rawInput = new Vector2(xInput, yInput);
        smoothVelocity = LocomotionJuiceUtility.StepSmoothVelocity(
            smoothVelocity,
            rawInput,
            moveSpeed,
            moveAcceleration,
            moveDeceleration,
            turnaroundAcceleration,
            Time.deltaTime);

        rb.velocity = new Vector2(smoothVelocity.x, rb.gravityScale > 0.05f ? rb.velocity.y : smoothVelocity.y);
    }

    private IEnumerator DashRoutine(Vector2 dashDir)
    {
        isDashing = true;
        canMove = false;
        isInvincible = true;
        lastDashTime = Time.time;

        Vector2 dirVec = dashDir.sqrMagnitude > 0.001f ? dashDir.normalized : (facingRight ? Vector2.right : Vector2.left);

        // Hadapkan player ke arah horizontal dash jika belum menghadap ke sana
        if (dirVec.x > 0.05f && !facingRight)
        {
            Flip();
        }
        else if (dirVec.x < -0.05f && facingRight)
        {
            Flip();
        }

        // Trigger animasi Dash di Animator
        if (anim != null)
        {
            anim.SetTrigger("dash");
        }

        // Putar suara Dash (whoosh)
        PlayDashSound();

        // Nonaktifkan gravitasi sementara agar gerak dash lurus 360° & konsisten
        float originalGravity = rb != null ? rb.gravityScale : 1f;
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.velocity = dirVec * dashSpeed;
        }

        yield return new WaitForSeconds(dashDuration);

        // Kembalikan gravitasi dan kurangi momentum secara mulus
        if (rb != null)
        {
            rb.gravityScale = originalGravity;
            rb.velocity = new Vector2(rb.velocity.x * 0.3f, rb.velocity.y * 0.3f);
        }

        isDashing = false;
        canMove = true;
        isInvincible = false;
    }

    private void PlayDashSound()
    {
        AudioClip clip = (usePlayerAudioPack && packDash != null)
            ? packDash
            : (dashSound != null ? dashSound : jumpSound);
        AudioSource targetSrc = sfxSource != null ? sfxSource : audioSource;
        if (targetSrc != null && clip != null)
        {
            targetSrc.pitch = Random.Range(0.96f, 1.04f);
            targetSrc.PlayOneShot(clip, sfxVolume * 0.9f);
        }
    }

    public void PerformJump()
    {
        if (rb != null)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
            PlayJumpSound();
        }
    }

    public void PerformDash(float dir = 0f)
    {
        Vector2 dashVec = dir != 0f ? new Vector2(dir, 0f) : GetAimDirection();
        if (!isDashing)
        {
            StartCoroutine(DashRoutine(dashVec));
        }
    }

    protected override void OnHealthChanged()
    {
        if (healthSlider != null)
        {
            healthSlider.value = currentHealth;
        }
    }

    // --- LOGIKA MATI TERBARU ---
    protected override void Die()
    {
        if (isDead) return;

        isDead = true;
        isDashing = false;
        isAttacking = false;
        currentComboStep = 0;
        hasHitEnemyInCombo = false;
        SetSwordGlow(false);
        canMove = false;
        StopAllCoroutines();
        rb.velocity = Vector2.zero;
        rb.simulated = false; // Mencegah player jatuh ke bawah terus

        // Matikan collider agar tidak terkena damage lagi
        if (col != null)
            col.enabled = false;

        // Putar suara mati dari slot yang kamu isi (Dark Souls Sound)
        if (deathSound != null)
        {
            // PlayClipAtPoint lebih aman karena tetap bunyi meskipun AudioSource mati
            AudioSource.PlayClipAtPoint(deathSound, transform.position);
        }

        // Jalankan animasi mati di Animator
        if (anim != null)
        {
            anim.SetTrigger("Die");
        }

        // CATATAN: Tidak memanggil base.Die() karena:
        // - base.Die() akan SetTrigger("Die") lagi (double trigger)
        // - base.Die() akan lempar player ke atas (rb.velocity = (0,8))
        // - base.Die() akan Destroy(gameObject, 2f) → player hilang sebelum Game Over tampil

        // Munculkan panel Game Over
        if (UI.instance != null)
        {
            UI.instance.ShowGameOver();
        }
    }

    protected override void HandleAnimations()
    {
        if (anim == null) return;

        float speedNorm = moveSpeed > 0.01f ? Mathf.Clamp01(smoothVelocity.magnitude / moveSpeed) : 0f;
        float blendT = LocomotionJuiceUtility.ExpFactor(18f, Time.deltaTime);
        animVelocitySmooth = Mathf.Lerp(animVelocitySmooth, speedNorm, blendT);
        if (animVelocitySmooth < 0.015f && Mathf.Abs(xInput) < 0.05f && Mathf.Abs(yInput) < 0.05f)
            animVelocitySmooth = 0f;

        Vector2 dir = LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDir);
        animMoveDirSmooth = Vector2.Lerp(animMoveDirSmooth, dir, blendT);

        anim.SetFloat("moveX", animMoveDirSmooth.x);
        anim.SetFloat("moveY", animMoveDirSmooth.y);
        anim.SetFloat("xVelocity", animVelocitySmooth);
        anim.SetFloat("yVelocity", yInput);
        anim.SetBool("isGrounded", isGrounded);

        if (!isDead && !isAttacking && !isDashing && isGrounded && animVelocitySmooth > 0.06f)
            anim.speed = Mathf.Clamp(0.76f + animVelocitySmooth * 0.34f, 0.80f, 1.12f);
        else
            anim.speed = 1f;
    }

    private void LateUpdate()
    {
        if (isDead || isAttacking || isDashing || !isGrounded)
        {
            if (anim != null) anim.speed = 1f;
            if (juiceState.active)
            {
                juiceState.ResetVisuals();
                transform.localScale = new Vector3(baseTransformScale.x * facingDir, baseTransformScale.y, baseTransformScale.z);
                transform.localRotation = Quaternion.identity;
            }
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
            out float sx,
            out float sy,
            out float leanDeg,
            out _,
            out _);

        transform.localScale = new Vector3(baseTransformScale.x * facingDir * sx, baseTransformScale.y * sy, baseTransformScale.z);
        transform.localRotation = Quaternion.Euler(0f, 0f, leanDeg);
    }

    protected override void HandleFlip()
    {
        if (isAttacking && Mathf.Abs(currentAttackDir.y) > 0.5f) return;
        // Hanya flip saat bergerak horizontal
        // Saat bergerak vertikal (atas/bawah), jangan flip — biarkan sprite arah atas/bawah yang tampil
        if (xInput > 0f && !facingRight) Flip();
        else if (xInput < 0f && facingRight) Flip();
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 dir = LocomotionJuiceUtility.SnapToCardinal4(lastMoveDir, lastMoveDir, facingDir);
        LocomotionJuiceUtility.DrawLongSwordHitboxGizmo(
            transform.position, dir, longSwordForwardOffset, attackRange, longSwordWidth, currentComboStep >= 3);
    }
}