using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengatur sistem progresi 3 Pembatas Zona + Wave Skeleton & Demon Guard + Boss Stage KING DEMON SLIME.
/// - Pembatas 1 (Graveyard East Exit x=-12.8): Keluar Skeleton + Demon Guard, buka saat semua tewas.
/// - Pembatas 2 (Broken Bridge West x=+8.2): Keluar Skeleton + Demon Guard di Hutan & Desa, buka saat semua tewas.
/// - Pembatas 3 (Castle Courtyard Boss Gate x=+33.1): Keluar pasukan Courtyard, buka saat semua tewas.
/// - Boss Stage (Boss Arena x=+42.25): Hadapi KING DEMON SLIME (+ Top-Center Boss HP Bar + Victory).
/// </summary>
public class ZoneProgressionController : MonoBehaviour
{
    [Header("=== SERIALIZED ENEMY & BARRIER ASSETS ===")]
    [SerializeField] private RuntimeAnimatorController skeletonAnimator;
    [SerializeField] private RuntimeAnimatorController demonAnimator;
    [SerializeField] private Sprite skeletonIdleSprite;
    [SerializeField] private Sprite demonIdleSprite;
    [SerializeField] private Sprite energyBarrierSprite;
    [SerializeField] private Sprite barrierPylonSprite;
    [SerializeField] private Sprite fxLavaPoolSprite;
    [SerializeField] private Sprite fxFireballSprite;
    [SerializeField] private Sprite fxSlashSprite;

    private class BarrierInstance
    {
        public GameObject root;
        public SpriteRenderer beamSr;
        public Collider2D blockCollider;
        public bool cleared;
    }

    private BarrierInstance barrier1;
    private BarrierInstance barrier2;
    private BarrierInstance barrier3;
    private BarrierInstance bossBackSeal;

    private readonly List<DemonEnemy> activeWaveEnemies = new List<DemonEnemy>();
    private DemonEnemy bossEnemy;
    private Transform runtimeWaveRoot;

    private GameSceneManager mgr;
    private Transform playerTr;

    // 0 = before Wave 1, 1 = Wave 1 fighting, 2 = Wave 1 cleared (can enter Forest),
    // 3 = Wave 2 fighting, 4 = Wave 2 cleared (can cross Bridge),
    // 5 = Wave 3 fighting, 6 = Wave 3 cleared (can enter Boss Arena),
    // 7 = Boss fight active, 8 = Stage Cleared!
    private int progressStage = 0;

    // UI Refs (Mission Pill, Boss HP Bar, Victory Panel)
    private TMP_Text txtObjectivePill;
    private GameObject bossBarRoot;
    private Slider bossHpSlider;
    private TMP_Text txtBossHp;
    private GameObject victoryRoot;

    private void Start()
    {
        mgr = GameSceneManager.Instance ?? FindObjectOfType<GameSceneManager>();
        var p = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
        if (p != null) playerTr = p.transform;

        if (energyBarrierSprite == null)
            energyBarrierSprite = Resources.Load<Sprite>("EnergyBarrier");
        if (barrierPylonSprite == null)
            barrierPylonSprite = Resources.Load<Sprite>("Stage1/NewEnv/pillar_rune_a");
        if (fxLavaPoolSprite == null)
            fxLavaPoolSprite = Resources.Load<Sprite>("FX/fx_lava_pool");
        if (fxFireballSprite == null)
            fxFireballSprite = Resources.Load<Sprite>("FX/fx_thick_fireball");
        if (fxSlashSprite == null)
            fxSlashSprite = Resources.Load<Sprite>("FX/fx_slash_cross");

        runtimeWaveRoot = new GameObject("WaveMonsters_Runtime").transform;

        // Pastikan template DemonGuard kecil lama di scene tetap nonaktif (Boss Demon Slime hanya di Boss Arena)
        var oldEc = GameObject.Find("EnemyContainer");
        if (oldEc != null) oldEc.SetActive(false);

        BuildProgressHUD();
        SpawnAllZoneBarriers();
        UpdateObjectiveText("Masuki Ruined Graveyard untuk memicu Wave 1");
    }

    private void Update()
    {
        if (playerTr == null)
        {
            var p = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
            if (playerTr == null) return;
        }

        float px = playerTr.position.x;

        if (progressStage == 0 && px >= -33.0f)
        {
            TriggerWave1();
        }
        else if (progressStage == 2 && px >= -11.5f)
        {
            TriggerWave2();
        }
        else if (progressStage == 4 && px >= 19.6f)
        {
            TriggerWave3();
        }
        else if (progressStage == 6 && px >= 36.2f)
        {
            TriggerBossStage();
        }

        PulseBarrierVisuals();
        UpdateBossBarUI();
    }

    // =========================================================================
    // BUILD 3 BARRIERS + BOSS LOCK SEAL
    // =========================================================================
    private void SpawnAllZoneBarriers()
    {
        barrier1 = CreateEnergyBarrier("Pembatas_1_Graveyard",   -12.8f,  2.25f, 4.6f, new Color(0.75f, 0.25f, 1.0f));
        barrier2 = CreateEnergyBarrier("Pembatas_2_Bridge",       8.15f,  0.25f, 4.4f, new Color(0.65f, 0.20f, 1.0f));
        barrier3 = CreateEnergyBarrier("Pembatas_3_Courtyard",   33.10f, -0.15f, 4.4f, new Color(0.95f, 0.20f, 0.65f));
        bossBackSeal = CreateEnergyBarrier("BossArena_BackSeal", 34.40f, -1.10f, 4.6f, new Color(0.95f, 0.18f, 0.42f));
        SetBarrierActive(bossBackSeal, false);
    }

    private BarrierInstance CreateEnergyBarrier(string goName, float x, float pathY, float visualHeightUnits, Color tint)
    {
        var root = new GameObject(goName);
        root.transform.position = new Vector3(x, 0f, 0f);

        // Collider penuh setinggi map (-12..+12) agar player tidak bisa meloncati lewat pinggir hutan
        var col = root.AddComponent<BoxCollider2D>();
        col.offset = Vector2.zero;
        col.size = new Vector2(0.95f, 25.0f);
        col.isTrigger = false;

        // Visual tirai energi tepat di jalur jalan
        var beamGo = new GameObject("EnergyBeam");
        beamGo.transform.SetParent(root.transform, false);
        beamGo.transform.localPosition = new Vector3(0f, pathY, 0f);
        // EnergyBarrier.png = 64x512 @ 64PPU (1.0 x 8.0 world units)
        beamGo.transform.localScale = new Vector3(0.45f, visualHeightUnits / 8.0f, 1f);

        var sr = beamGo.AddComponent<SpriteRenderer>();
        sr.sprite = energyBarrierSprite;
        sr.color = new Color(tint.r, tint.g, tint.b, 0.80f);
        var ys = beamGo.AddComponent<YSortSprite>();
        ys.Configure(0f, 12, false);

        // Dua pilar rune penjaga batas jalan di atas & bawah mulut jalan
        if (barrierPylonSprite != null)
        {
            CreatePylon(root.transform, "Pylon_Top",    pathY + visualHeightUnits * 0.45f);
            CreatePylon(root.transform, "Pylon_Bottom", pathY - visualHeightUnits * 0.50f);
        }

        return new BarrierInstance
        {
            root = root,
            beamSr = sr,
            blockCollider = col,
            cleared = false
        };
    }

    private void CreatePylon(Transform parent, string name, float py)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, py, 0f);
        go.transform.localScale = new Vector3(0.68f, 0.68f, 1f);

        var psr = go.AddComponent<SpriteRenderer>();
        psr.sprite = barrierPylonSprite;
        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(0f, 0, false);
    }

    private void SetBarrierActive(BarrierInstance b, bool active)
    {
        if (b == null || b.root == null) return;
        b.root.SetActive(active);
        if (b.blockCollider != null) b.blockCollider.enabled = active;
    }

    private void UnlockBarrier(BarrierInstance b, string bannerMessage)
    {
        if (b == null || b.cleared) return;
        b.cleared = true;
        if (mgr != null && b.beamSr != null)
        {
            mgr.ShowZoneBurstFX(b.beamSr.transform.position);
            mgr.CameraShake(0.18f, 0.14f);
            mgr.ShowSkillBanner(bannerMessage);
        }
        SetBarrierActive(b, false);
    }

    private void PulseBarrierVisuals()
    {
        float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f);
        PulseSingle(barrier1, p);
        PulseSingle(barrier2, p);
        PulseSingle(barrier3, p);
        PulseSingle(bossBackSeal, p);
    }

    private static void PulseSingle(BarrierInstance b, float p)
    {
        if (b == null || b.cleared || b.root == null || !b.root.activeSelf || b.beamSr == null) return;
        Color c = b.beamSr.color;
        c.a = Mathf.Lerp(0.42f, 0.88f, p);
        b.beamSr.color = c;
    }

    // =========================================================================
    // 3 MONSTER WAVES + BOSS STAGE TRIGGERS
    // =========================================================================
    private void TriggerWave1()
    {
        progressStage = 1;
        activeWaveEnemies.Clear();

        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-26.5f, -1.7f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-24.0f, -2.5f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-21.2f, -3.0f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-17.8f,  0.7f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-15.5f,  1.8f));

        mgr?.ShowSkillBanner("PEMBATAS 1 AKTIF! Sapu semua Skeleton di Graveyard!");
        RefreshWaveCounterText();
    }

    private void TriggerWave2()
    {
        progressStage = 3;
        activeWaveEnemies.Clear();

        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-8.2f,  3.5f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-5.2f,  1.2f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(-3.2f,  0.4f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2( 1.8f, -0.9f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2( 5.4f, -0.3f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2( 6.4f,  0.9f));

        mgr?.ShowSkillBanner("PEMBATAS 2 AKTIF! Bersihkan Skeleton Hutan & Desa!");
        RefreshWaveCounterText();
    }

    private void TriggerWave3()
    {
        progressStage = 5;
        activeWaveEnemies.Clear();

        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(23.5f,  2.8f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(25.2f, -0.1f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(26.6f,  4.2f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(28.8f, -2.6f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(30.4f, -1.6f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, new Vector2(30.6f,  1.5f));

        mgr?.ShowSkillBanner("PEMBATAS 3 AKTIF! Sapu Skeleton Castle Courtyard!");
        RefreshWaveCounterText();
    }

    private void TriggerBossStage()
    {
        progressStage = 7;
        activeWaveEnemies.Clear();

        SetBarrierActive(bossBackSeal, true);

        bossEnemy = SpawnEnemy(DemonEnemy.EnemyArchetype.BossDemonSlime, new Vector2(43.2f, -1.35f));
        if (bossEnemy != null)
        {
            bossEnemy.WakeUpBoss();
            bossEnemy.OnBossEnrageSummon += HandleBossEnrageSummon;
        }

        if (bossBarRoot != null) bossBarRoot.SetActive(true);
        mgr?.CameraShake(0.35f, 0.30f);
        mgr?.ShowSkillBanner("BOSS STAGE! Hadapi KING DEMON SLIME!");
        UpdateObjectiveText("BOSS STAGE: Kalahkan KING DEMON SLIME!");
    }

    private void HandleBossEnrageSummon(Vector2 bossPos)
    {
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, bossPos + new Vector2(-2.6f,  1.8f));
        SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, bossPos + new Vector2(-2.6f, -1.8f));
    }

    // =========================================================================
    // ENEMY SPAWNER (SKELETON / DEMON GUARD / BOSS DEMON SLIME)
    // =========================================================================
    private DemonEnemy SpawnEnemy(DemonEnemy.EnemyArchetype kind, Vector2 pos)
    {
        string goName = kind == DemonEnemy.EnemyArchetype.Skeleton ? "Enemy_Skeleton"
                      : kind == DemonEnemy.EnemyArchetype.BossDemonSlime ? "Boss_KingDemonSlime"
                      : "Enemy_DemonGuard";

        var go = new GameObject(goName);
        go.transform.SetParent(runtimeWaveRoot, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.tag = "Enemy";

        float sc = kind == DemonEnemy.EnemyArchetype.Skeleton ? 1.65f
                 : kind == DemonEnemy.EnemyArchetype.BossDemonSlime ? 1.48f
                 : 0.78f;
        go.transform.localScale = new Vector3(sc, sc, 1f);

        var esr = go.AddComponent<SpriteRenderer>();
        var anim = go.AddComponent<Animator>();

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.drag = 5f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        var col = go.AddComponent<BoxCollider2D>();
        if (kind == DemonEnemy.EnemyArchetype.Skeleton)
        {
            col.offset = new Vector2(0f, -0.15f);
            col.size = new Vector2(0.55f, 0.65f);
        }
        else if (kind == DemonEnemy.EnemyArchetype.BossDemonSlime)
        {
            col.offset = new Vector2(0f, -0.45f);
            col.size = new Vector2(1.25f, 1.05f);
        }
        else
        {
            col.offset = new Vector2(0f, -0.35f);
            col.size = new Vector2(0.85f, 0.85f);
        }

        var ys = go.AddComponent<YSortSprite>();
        float footOff = kind == DemonEnemy.EnemyArchetype.Skeleton ? -0.65f
                      : kind == DemonEnemy.EnemyArchetype.BossDemonSlime ? -1.15f
                      : -0.60f;
        ys.Configure(footOff, 0, true);

        var ai = go.AddComponent<DemonEnemy>();
        RuntimeAnimatorController ctrl = kind == DemonEnemy.EnemyArchetype.Skeleton ? skeletonAnimator : demonAnimator;
        Sprite spr = kind == DemonEnemy.EnemyArchetype.Skeleton ? skeletonIdleSprite : demonIdleSprite;
        GameObject pObj = playerTr != null ? playerTr.gameObject : GameObject.Find("Player_Aether");

        ai.Configure(
            kind, pObj, mgr, ctrl, spr,
            fxLavaPoolSprite, fxFireballSprite, fxSlashSprite,
            dormant: false
        );

        ai.OnDied += HandleEnemyDied;
        activeWaveEnemies.Add(ai);

        mgr?.ShowZoneBurstFX(pos);
        return ai;
    }

    private void HandleEnemyDied(DemonEnemy dead)
    {
        mgr?.RegisterEnemyKill();

        if (dead != null && dead.IsBoss)
        {
            progressStage = 8;
            SetBarrierActive(bossBackSeal, false);
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            UpdateObjectiveText("STAGE CLEAR! KING DEMON SLIME berhasil dikalahkan!");
            StartCoroutine(ShowVictoryDelayed());
            return;
        }

        int alive = CountLivingEnemies();
        RefreshWaveCounterText();

        if (alive == 0)
        {
            if (progressStage == 1)
            {
                progressStage = 2;
                UnlockBarrier(barrier1, "PEMBATAS 1 TERBUKA! Lanjut ke Dark Forest!");
                UpdateObjectiveText("Masuki Dark Forest untuk Wave 2");
            }
            else if (progressStage == 3)
            {
                progressStage = 4;
                UnlockBarrier(barrier2, "PEMBATAS 2 TERBUKA! Seberangi Jembatan ke Castle Courtyard!");
                UpdateObjectiveText("Seberangi Jembatan menuju Castle Courtyard");
            }
            else if (progressStage == 5)
            {
                progressStage = 6;
                UnlockBarrier(barrier3, "PEMBATAS 3 TERBUKA! Masuki Boss Arena!");
                UpdateObjectiveText("Masuki Boss Arena — Hadapi KING DEMON SLIME!");
            }
        }
    }

    private int CountLivingEnemies()
    {
        int cnt = 0;
        for (int i = activeWaveEnemies.Count - 1; i >= 0; i--)
        {
            var e = activeWaveEnemies[i];
            if (e == null || e.IsDead || e.IsBoss) continue;
            cnt++;
        }
        return cnt;
    }

    private void RefreshWaveCounterText()
    {
        int alive = CountLivingEnemies();
        if (progressStage == 1)
            UpdateObjectiveText($"PEMBATAS 1 • Sapu Skeleton Graveyard ({alive} tersisa)");
        else if (progressStage == 3)
            UpdateObjectiveText($"PEMBATAS 2 • Sapu Skeleton Hutan & Desa ({alive} tersisa)");
        else if (progressStage == 5)
            UpdateObjectiveText($"PEMBATAS 3 • Sapu Skeleton Courtyard ({alive} tersisa)");
    }

    // =========================================================================
    // HUD: OBJECTIVE PILL + TOP-CENTER BOSS HP BAR + VICTORY OVERLAY
    // =========================================================================
    private void BuildProgressHUD()
    {
        var canvasGo = GameObject.Find("Canvas_HUD");
        if (canvasGo == null) return;
        Transform canvasTr = canvasGo.transform;

        // 1. Objective Pill (Top Center-Left clear of TopRight_Minimap & TopLeft_HUD)
        var objGo = new GameObject("Panel_WaveObjective", typeof(RectTransform), typeof(Image));
        objGo.transform.SetParent(canvasTr, false);
        var ort = objGo.GetComponent<RectTransform>();
        ort.anchorMin = new Vector2(0.5f, 1f);
        ort.anchorMax = new Vector2(0.5f, 1f);
        ort.pivot = new Vector2(0.5f, 1f);
        ort.anchoredPosition = new Vector2(0f, -14f);
        ort.sizeDelta = new Vector2(460f, 34f);

        var oimg = objGo.GetComponent<Image>();
        oimg.color = new Color(0.08f, 0.05f, 0.16f, 0.86f);
        var oOutline = objGo.AddComponent<Outline>();
        oOutline.effectColor = new Color(0.65f, 0.30f, 0.96f, 0.9f);
        oOutline.effectDistance = new Vector2(1.5f, -1.5f);

        var txtGo = new GameObject("Txt_Objective", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(objGo.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12f, 2f); trt.offsetMax = new Vector2(-12f, -2f);
        txtObjectivePill = txtGo.GetComponent<TextMeshProUGUI>();
        txtObjectivePill.fontSize = 14f;
        txtObjectivePill.fontStyle = FontStyles.Bold;
        txtObjectivePill.alignment = TextAlignmentOptions.Center;
        txtObjectivePill.color = new Color(0.95f, 0.88f, 1f, 1f);

        // 2. Boss HP Bar (below Objective Pill when in Boss Stage)
        bossBarRoot = new GameObject("Panel_BossHealth", typeof(RectTransform), typeof(Image));
        bossBarRoot.transform.SetParent(canvasTr, false);
        var brt = bossBarRoot.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 1f);
        brt.anchorMax = new Vector2(0.5f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -56f);
        brt.sizeDelta = new Vector2(480f, 46f);
        var bbg = bossBarRoot.GetComponent<Image>();
        bbg.color = new Color(0.10f, 0.04f, 0.14f, 0.90f);
        var bOut = bossBarRoot.AddComponent<Outline>();
        bOut.effectColor = new Color(0.92f, 0.25f, 0.45f, 0.95f);
        bOut.effectDistance = new Vector2(1.5f, -1.5f);

        var titleGo = new GameObject("Txt_BossTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(bossBarRoot.transform, false);
        var btrt = titleGo.GetComponent<RectTransform>();
        btrt.anchorMin = new Vector2(0f, 0.5f); btrt.anchorMax = new Vector2(1f, 1f);
        btrt.offsetMin = new Vector2(10f, 0f); btrt.offsetMax = new Vector2(-10f, -2f);
        var titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
        titleTmp.text = "KING DEMON SLIME";
        titleTmp.fontSize = 14f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(1f, 0.78f, 0.45f, 1f);

        var sliderGo = new GameObject("Slider_BossHP", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(bossBarRoot.transform, false);
        var srt = sliderGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0.48f);
        srt.offsetMin = new Vector2(14f, 6f); srt.offsetMax = new Vector2(-14f, -2f);

        var barBg = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        barBg.transform.SetParent(sliderGo.transform, false);
        var bgRt = barBg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        barBg.GetComponent<Image>().color = new Color(0.18f, 0.08f, 0.15f, 1f);

        var fillArea = new GameObject("FillArea", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        var faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero; faRt.anchorMax = Vector2.one;
        faRt.offsetMin = Vector2.zero; faRt.offsetMax = Vector2.zero;

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(fillArea.transform, false);
        var flRt = fillGo.GetComponent<RectTransform>();
        flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one;
        flRt.offsetMin = Vector2.zero; flRt.offsetMax = Vector2.zero;
        fillGo.GetComponent<Image>().color = new Color(0.88f, 0.18f, 0.38f, 1f);

        bossHpSlider = sliderGo.GetComponent<Slider>();
        bossHpSlider.fillRect = flRt;
        bossHpSlider.minValue = 0f;
        bossHpSlider.maxValue = 1f;
        bossHpSlider.value = 1f;
        bossHpSlider.interactable = false;

        var hpTxtGo = new GameObject("Txt_BossHP", typeof(RectTransform), typeof(TextMeshProUGUI));
        hpTxtGo.transform.SetParent(sliderGo.transform, false);
        var hrt = hpTxtGo.GetComponent<RectTransform>();
        hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
        hrt.offsetMin = Vector2.zero; hrt.offsetMax = Vector2.zero;
        txtBossHp = hpTxtGo.GetComponent<TextMeshProUGUI>();
        txtBossHp.fontSize = 11f;
        txtBossHp.fontStyle = FontStyles.Bold;
        txtBossHp.alignment = TextAlignmentOptions.Center;
        txtBossHp.color = Color.white;

        bossBarRoot.SetActive(false);
    }

    private void UpdateObjectiveText(string msg)
    {
        if (txtObjectivePill != null) txtObjectivePill.text = msg;
    }

    private void UpdateBossBarUI()
    {
        if (bossBarRoot == null || !bossBarRoot.activeSelf || bossEnemy == null) return;
        if (bossHpSlider != null) bossHpSlider.value = bossEnemy.HpNormalized;
        if (txtBossHp != null) txtBossHp.text = $"{bossEnemy.CurrentHp} / {bossEnemy.MaxHp}";
    }

    private IEnumerator ShowVictoryDelayed()
    {
        mgr?.ShowSkillBanner("VICTORY! KING DEMON SLIME DIKALAHKAN!");
        yield return new WaitForSeconds(1.8f);
        BuildVictoryPanel();
    }

    private void BuildVictoryPanel()
    {
        if (victoryRoot != null) { victoryRoot.SetActive(true); return; }
        var canvasGo = GameObject.Find("Canvas_HUD");
        if (canvasGo == null) return;

        victoryRoot = new GameObject("Panel_StageClearVictory", typeof(RectTransform), typeof(Image));
        victoryRoot.transform.SetParent(canvasGo.transform, false);
        var rt = victoryRoot.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 220f);
        victoryRoot.GetComponent<Image>().color = new Color(0.08f, 0.04f, 0.16f, 0.94f);
        var outl = victoryRoot.AddComponent<Outline>();
        outl.effectColor = new Color(0.82f, 0.45f, 1f, 1f);
        outl.effectDistance = new Vector2(2f, -2f);

        var tGo = new GameObject("Txt_VictoryTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGo.transform.SetParent(victoryRoot.transform, false);
        var trt = tGo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.52f); trt.anchorMax = new Vector2(1f, 0.92f);
        trt.offsetMin = new Vector2(16f, 0f); trt.offsetMax = new Vector2(-16f, 0f);
        var tmp = tGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "STAGE CLEAR!\nKING DEMON SLIME DIKALAHKAN";
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.88f, 0.48f, 1f);

        CreateVictoryButton(victoryRoot.transform, "MAIN LAGI", new Vector2(-95f, -52f),
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        CreateVictoryButton(victoryRoot.transform, "MAIN MENU", new Vector2(95f, -52f),
            () => SceneManager.LoadScene("Main Menu"));
    }

    private static void CreateVictoryButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var bGo = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        bGo.transform.SetParent(parent, false);
        var brt = bGo.GetComponent<RectTransform>();
        brt.sizeDelta = new Vector2(160f, 42f);
        brt.anchoredPosition = pos;
        bGo.GetComponent<Image>().color = new Color(0.42f, 0.18f, 0.72f, 1f);
        bGo.GetComponent<Button>().onClick.AddListener(onClick);

        var txtGo = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(bGo.transform, false);
        var trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 15f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
    }
}
