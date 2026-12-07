using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Mengatur sistem progresi 2 Pembatas Zona + 3 Wave Skeleton bertahap di Stage 1.
/// - Pembatas 1 (Graveyard East Exit x=-12.8): Skeleton bangkit bertahap dari kuburan, buka saat semua tewas.
/// - Pembatas 2 (Broken Bridge West x=+8.15): Skeleton Hutan & Desa muncul bertahap, buka saat semua tewas.
/// - Wave 3 (Castle Courtyard x=+19.6..+33.1): Pasukan Courtyard muncul bertahap hingga seluruh area dibersihkan.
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

    private static readonly Vector2[] GraveyardSkeletonSpawns = new Vector2[]
    {
        new Vector2(-27.625f, -0.48f), // Tepat di depan nisan A3_Grave_035 (barat-laut)
        new Vector2(-21.125f,  2.28f), // Tepat di depan nisan A3_Grave_033 (utara-tengah)
        new Vector2(-16.375f,  4.03f), // Tepat di depan nisan A3_Grave_037 (timur-laut)
        new Vector2(-24.500f, -5.20f), // Tepat di kuburan selatan & tulang A3_Grave_041
        new Vector2(-17.875f, -4.10f), // Tepat di depan nisan A3_Grave_044 (tenggara)
    };

    private static readonly Vector2[] ForestSkeletonSpawns = new Vector2[]
    {
        new Vector2(-8.2f,  3.5f),
        new Vector2(-5.2f,  1.2f),
        new Vector2(-3.2f,  0.4f),
        new Vector2( 1.8f, -0.9f),
        new Vector2( 5.4f, -0.3f),
        new Vector2( 6.4f,  0.9f),
    };

    private static readonly Vector2[] CourtyardSkeletonSpawns = new Vector2[]
    {
        new Vector2(23.5f,  2.8f),
        new Vector2(25.2f, -0.1f),
        new Vector2(26.6f,  4.2f),
        new Vector2(28.8f, -2.6f),
        new Vector2(30.4f, -1.6f),
        new Vector2(30.6f,  1.5f),
    };

    [Header("=== TIMED WAVE EMERGENCE ===")]
    [SerializeField] private float waveSpawnInterval = 2.6f;
    [SerializeField] private float waveMinNextDelay = 0.65f;

    private readonly List<SpriteRenderer> cursedGraveMarkers = new List<SpriteRenderer>();
    private int pendingWaveCount = 0;
    private Coroutine activeWaveSpawnRoutine;

    private BarrierInstance barrier1;
    private BarrierInstance barrier2;

    private readonly List<DemonEnemy> activeWaveEnemies = new List<DemonEnemy>();
    private Transform runtimeWaveRoot;

    private GameSceneManager mgr;
    private Transform playerTr;

    // 0 = before Wave 1, 1 = Wave 1 fighting, 2 = Wave 1 cleared (can enter Forest),
    // 3 = Wave 2 fighting, 4 = Wave 2 cleared (can cross Bridge),
    // 5 = Wave 3 fighting, 7 = Gate ending cutscene, 8 = Game Completed!
    private int progressStage = 0;

    // UI Refs (Mission Pill, Game Completed Panel)
    private TMP_Text txtObjectivePill;
    private GameObject gameCompletedRoot;
    private AudioSource cutsceneAudioSource;
    private Sprite radialGlowSprite;
    private bool keepPortalFXAlive = false;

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

        // Pastikan template EnemyContainer lama di scene tetap nonaktif
        var oldEc = GameObject.Find("EnemyContainer");
        if (oldEc != null) oldEc.SetActive(false);

        BuildProgressHUD();
        SpawnAllZoneBarriers();
        SpawnCursedGraveMarkers();
        UpdateObjectiveText("Masuki Ruined Graveyard untuk memicu Wave 1");
    }

    private void OnDisable()
    {
        keepPortalFXAlive = false;
        if (activeWaveSpawnRoutine != null)
        {
            StopCoroutine(activeWaveSpawnRoutine);
            activeWaveSpawnRoutine = null;
        }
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

        if (progressStage == 0 && px >= -31.0f)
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

        PulseBarrierVisuals();
        PulseCursedGraveMarkers();
    }

    // =========================================================================
    // BUILD 2 ZONE BARRIERS (GRAVEYARD + BRIDGE)
    // =========================================================================
    private void SpawnAllZoneBarriers()
    {
        barrier1 = CreateEnergyBarrier("Pembatas_1_Graveyard", -12.8f, 2.25f, 4.6f, new Color(0.75f, 0.25f, 1.0f));
        barrier2 = CreateEnergyBarrier("Pembatas_2_Bridge",     8.15f, 0.25f, 4.4f, new Color(0.65f, 0.20f, 1.0f));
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
    }

    private static void PulseSingle(BarrierInstance b, float p)
    {
        if (b == null || b.cleared || b.root == null || !b.root.activeSelf || b.beamSr == null) return;
        Color c = b.beamSr.color;
        c.a = Mathf.Lerp(0.42f, 0.88f, p);
        b.beamSr.color = c;
    }

    // =========================================================================
    // 3 TIMED MONSTER WAVES (GRAVEYARD -> FOREST -> CASTLE COURTYARD)
    // =========================================================================
    private void SpawnCursedGraveMarkers()
    {
        cursedGraveMarkers.Clear();
        Sprite markSpr = fxLavaPoolSprite != null ? fxLavaPoolSprite : energyBarrierSprite;
        if (markSpr == null) return;

        for (int i = 0; i < GraveyardSkeletonSpawns.Length; i++)
        {
            Vector2 pt = GraveyardSkeletonSpawns[i];
            var go = new GameObject($"GraveCurseMark_{i}");
            go.transform.position = new Vector3(pt.x, pt.y - 0.56f, 0f);
            go.transform.localScale = new Vector3(0.75f, 0.38f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = markSpr;
            sr.color = new Color(0.62f, 0.22f, 0.96f, 0.35f);
            sr.sortingOrder = Mathf.RoundToInt(-(pt.y - 0.56f) * 20f) - 20;
            cursedGraveMarkers.Add(sr);
        }
    }

    private void PulseCursedGraveMarkers()
    {
        if (cursedGraveMarkers.Count == 0) return;
        float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.8f);
        for (int i = 0; i < cursedGraveMarkers.Count; i++)
        {
            var sr = cursedGraveMarkers[i];
            if (sr != null)
                sr.color = new Color(0.62f, 0.22f, 0.96f, Mathf.Lerp(0.18f, 0.52f, p));
        }
    }

    private void ClearCursedGraveMarkerAt(int index)
    {
        if (index < 0 || index >= cursedGraveMarkers.Count) return;
        if (cursedGraveMarkers[index] != null)
            Destroy(cursedGraveMarkers[index].gameObject);
        cursedGraveMarkers[index] = null;
    }

    private void ClearCursedGraveMarkers()
    {
        for (int i = 0; i < cursedGraveMarkers.Count; i++)
        {
            if (cursedGraveMarkers[i] != null)
                Destroy(cursedGraveMarkers[i].gameObject);
        }
        cursedGraveMarkers.Clear();
    }

    private void TriggerWave1()
    {
        StartTimedWave(1, GraveyardSkeletonSpawns, true, "PEMBATAS 1 AKTIF! Skeleton bangkit bertahap dari kuburan!");
    }

    private void TriggerWave2()
    {
        StartTimedWave(3, ForestSkeletonSpawns, false, "PEMBATAS 2 AKTIF! Skeleton Hutan & Desa muncul bertahap!");
    }

    private void TriggerWave3()
    {
        StartTimedWave(5, CourtyardSkeletonSpawns, false, "GELOMBANG TERAKHIR! Pasukan Castle Courtyard muncul bertahap!");
    }

    private void StartTimedWave(int stageIndex, Vector2[] spawnPoints, bool clearGraveMarks, string bannerMessage)
    {
        progressStage = stageIndex;
        activeWaveEnemies.Clear();
        pendingWaveCount = spawnPoints != null ? spawnPoints.Length : 0;

        if (activeWaveSpawnRoutine != null)
            StopCoroutine(activeWaveSpawnRoutine);
        activeWaveSpawnRoutine = StartCoroutine(TimedWaveSpawnRoutine(spawnPoints, clearGraveMarks));

        mgr?.ShowSkillBanner(bannerMessage);
        RefreshWaveCounterText();
    }

    private IEnumerator TimedWaveSpawnRoutine(Vector2[] spawnPoints, bool clearGraveMarks)
    {
        if (spawnPoints != null)
        {
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (clearGraveMarks)
                    ClearCursedGraveMarkerAt(i);

                var sk = SpawnEnemy(DemonEnemy.EnemyArchetype.Skeleton, spawnPoints[i], dormant: true, showSpawnVfx: false);
                if (sk != null)
                    sk.PlayGraveEmerge(0f);

                pendingWaveCount = Mathf.Max(0, spawnPoints.Length - 1 - i);
                RefreshWaveCounterText();

                if (i < spawnPoints.Length - 1)
                {
                    float waited = 0f;
                    float interval = Mathf.Max(0.8f, waveSpawnInterval);
                    while (waited < interval)
                    {
                        waited += Time.deltaTime;
                        if (waited >= waveMinNextDelay && CountLivingEnemies() == 0)
                            break;
                        yield return null;
                    }
                }
            }
        }

        pendingWaveCount = 0;
        if (clearGraveMarks)
            ClearCursedGraveMarkers();
        activeWaveSpawnRoutine = null;
        RefreshWaveCounterText();
        CheckWaveCleared();
    }

    // =========================================================================
    // ENEMY SPAWNER (SKELETON / DEMON GUARD)
    // =========================================================================
    private DemonEnemy SpawnEnemy(DemonEnemy.EnemyArchetype kind, Vector2 pos, bool dormant = false, bool showSpawnVfx = true)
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
            dormant: dormant
        );

        ai.OnDied += HandleEnemyDied;
        activeWaveEnemies.Add(ai);

        if (showSpawnVfx)
            mgr?.ShowZoneBurstFX(pos);
        return ai;
    }

    private void HandleEnemyDied(DemonEnemy dead)
    {
        mgr?.RegisterEnemyKill();

        if (progressStage == 0)
        {
            TriggerWave1();
            return;
        }

        RefreshWaveCounterText();
        CheckWaveCleared();
    }

    private void CheckWaveCleared()
    {
        int totalRemaining = CountRemainingWaveEnemies();
        if (totalRemaining > 0) return;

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
            progressStage = 7;
            Vector3 fxPos = playerTr != null ? playerTr.position : new Vector3(26.3f, 2f, 0f);
            mgr?.ShowZoneBurstFX(fxPos);
            mgr?.CameraShake(0.20f, 0.16f);
            mgr?.ShowSkillBanner("SEMUA MUSUH DIKALAHKAN!");
            UpdateObjectiveText("Semua musuh kalah! Gerbang Sihir memanggil Aether...");
            StartCoroutine(GateEndingCutsceneRoutine());
        }
    }

    private int CountRemainingWaveEnemies()
    {
        bool timedWaveActive = progressStage == 1 || progressStage == 3 || progressStage == 5;
        int pending = timedWaveActive ? pendingWaveCount : 0;
        return CountLivingEnemies() + pending;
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
        int alive = CountRemainingWaveEnemies();
        if (progressStage == 1)
            UpdateObjectiveText($"PEMBATAS 1 • Sapu Skeleton Graveyard ({alive} tersisa)");
        else if (progressStage == 3)
            UpdateObjectiveText($"PEMBATAS 2 • Sapu Skeleton Hutan & Desa ({alive} tersisa)");
        else if (progressStage == 5)
            UpdateObjectiveText($"GELOMBANG TERAKHIR • Sapu Skeleton Courtyard ({alive} tersisa)");
    }

    // =========================================================================
    // HUD: OBJECTIVE PILL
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
    }

    private void UpdateObjectiveText(string msg)
    {
        if (txtObjectivePill != null) txtObjectivePill.text = msg;
    }

    // =========================================================================
    // AUTOMATIC GATE RITUAL -> CORNER FIRES -> RED DEMON EYES -> SWIRLING PORTAL -> GAME SELESAI
    // =========================================================================
    private IEnumerator GateEndingCutsceneRoutine()
    {
        yield return new WaitForSeconds(0.55f);

        if (mgr == null) mgr = GameSceneManager.Instance ?? FindObjectOfType<GameSceneManager>();
        if (playerTr == null)
        {
            var p = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
            if (p != null) playerTr = p.transform;
        }
        if (mgr == null || playerTr == null) yield break;

        mgr.BeginEndingCutscene();

        Transform mapProps = FindMapPropsRoot();
        Transform gateTr = FindPropByName(mapProps, "A6_SealedIronGate_197");
        Transform gargoyleLTr = FindPropByName(mapProps, "A6_Gargoyle_198");
        Transform gargoyleRTr = FindPropByName(mapProps, "A6_Gargoyle_199");
        List<Transform> cornerFires = CollectCourtyardFireProps(mapProps);

        Vector2 gatePos = gateTr != null ? (Vector2)gateTr.position : new Vector2(26.3f, 6.15f);
        SpriteRenderer gateSr = gateTr != null ? gateTr.GetComponent<SpriteRenderer>() : null;
        int gateSort = gateSr != null ? gateSr.sortingOrder : -123;

        // 1. Arahkan kamera sedikit maju dan jalankan Aether otomatis ke depan gerbang lingkaran sihir
        Vector2 curPos = playerTr.position;
        if (curPos.y > 3.2f && Mathf.Abs(curPos.x - gatePos.x) > 1.35f)
        {
            Vector2 centerApproach = new Vector2(gatePos.x, 3.0f);
            yield return AutoWalkAetherTo(centerApproach, 0.90f, false, 4.0f);
        }
        else if (curPos.y < 1.5f && Mathf.Abs(curPos.x - gatePos.x) > 2.2f)
        {
            Vector2 midApproach = new Vector2(gatePos.x, 2.2f);
            yield return AutoWalkAetherTo(midApproach, 0.90f, false, 4.0f);
        }

        mgr.SetCutsceneCamera(new Vector2(gatePos.x, gatePos.y - 0.10f), 4.65f);
        yield return AutoWalkAetherTo(new Vector2(gatePos.x, gatePos.y - 0.65f), 0.85f, false, 4.5f);
        // Langkah terakhir menyentuh gerbang lingkaran sihir (bypass NorthWall_Collider y=6.5 dengan halus)
        yield return AutoWalkAetherTo(new Vector2(gatePos.x, gatePos.y - 0.14f), 0.58f, true, 1.8f);
        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.up);

        // 2. Menyentuh Lingkaran Sihir -> Kilatan Ungu di pintu
        yield return new WaitForSeconds(0.20f);
        Vector2 runeCenter = new Vector2(gatePos.x, gatePos.y + 0.86f);
        UpdateObjectiveText("Lingkaran Sihir tersentuh — segel kuno bereaksi!");
        PlayCutsceneSound("Audio/star_1", 0.95f);
        PlayCutsceneSound("PlayerAudio/skill_3_sihir_void", 0.85f);
        SpawnTouchAndDoorPurpleFlash(gateSr, runeCenter, gateSort);
        mgr.CameraShake(0.14f, 0.18f);

        yield return new WaitForSeconds(0.50f);

        // 3. Api pada setiap sudut Castle Courtyard menyala terang
        UpdateObjectiveText("Api di setiap sudut menyala membara!");
        PlayCutsceneSound("Audio/star_2", 0.95f);
        List<SpriteRenderer> flareRenderers = IgniteCornerFires(cornerFires, gatePos, gateSort);
        keepPortalFXAlive = true;
        StartCoroutine(AnimateCornerFlamesLoop(flareRenderers));
        mgr.CameraShake(0.10f, 0.14f);

        yield return new WaitForSeconds(0.45f);

        // 4. Mata kedua Patung Iblis (Gargoyle Kiri & Kanan) langsung menyala merah!
        UpdateObjectiveText("Patung penjaga terbangun — Gerbang terbuka!");
        PlayCutsceneSound("PlayerAudio/skill_4_serangan_energi", 0.85f);
        PlayCutsceneSound("Audio/skill_ultimate_pop", 0.75f);
        List<Transform> demonEyes = IgniteGargoyleRedEyes(gargoyleLTr, gargoyleRTr);
        StartCoroutine(AnimateDemonRedEyesLoop(demonEyes));
        mgr.ShowSkillBanner("PENJAGA GERBANG BANGKIT!");
        mgr.CameraShake(0.22f, 0.20f);

        yield return new WaitForSeconds(0.65f);

        // 5. Pintu terbuka menjadi Portal berputar ("portal muter-muter")
        PlayCutsceneSound("Audio/star_3", 0.95f);
        PlayCutsceneSound("Audio/skill_ultimate", 0.90f);
        mgr.CameraShake(0.28f, 0.28f);
        mgr.ShowZoneBurstFX(new Vector2(gatePos.x, gatePos.y + 1.25f));
        mgr.ShowSkillBanner("PORTAL DIMENSI TERBUKA!");
        UpdateObjectiveText("Portal terbuka — Aether melangkah masuk otomatis!");

        OpenSwirlingPortalAtGate(gateTr, gateSr, gatePos, gateSort);

        yield return new WaitForSeconds(0.70f);

        // 6. Aether berjalan masuk otomatis ke dalam portal berputar
        Vector2 portalMouth = new Vector2(gatePos.x, gatePos.y + 0.78f);
        yield return AutoWalkAetherTo(portalMouth, 0.65f, true, 2.2f);
        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.up);

        yield return AbsorbAetherIntoPortal(new Vector2(gatePos.x, gatePos.y + 1.38f));

        yield return new WaitForSeconds(0.85f);

        // 7. Game Selesai
        progressStage = 8;
        UpdateObjectiveText("GAME SELESAI! Aether berhasil memasuki Portal!");
        BuildGameCompletedPanel();
    }

    private IEnumerator AutoWalkAetherTo(Vector2 target, float speedMul, bool ignoreCollisions, float maxSeconds)
    {
        if (playerTr == null || mgr == null) yield break;

        float elapsed = 0f;
        float stallTimer = 0f;
        Vector2 lastCheckPos = playerTr.position;
        bool bypassCollisions = ignoreCollisions;

        while (elapsed < maxSeconds && playerTr != null)
        {
            Vector2 pos = playerTr.position;
            Vector2 toTarget = target - pos;
            float dist = toTarget.magnitude;
            if (dist <= 0.14f)
                break;

            Vector2 dir = toTarget / dist;
            if (!bypassCollisions)
            {
                Vector2 alt = SteerAroundCourtyardObstacles(pos, dir);
                dir = alt;

                if ((pos - lastCheckPos).sqrMagnitude < 0.0004f)
                {
                    stallTimer += Time.deltaTime;
                    if (stallTimer >= 0.35f)
                        bypassCollisions = true;
                }
                else
                {
                    stallTimer = 0f;
                    lastCheckPos = pos;
                }
            }

            mgr.SetCutsceneMove(dir, speedMul, bypassCollisions);
            elapsed += Time.deltaTime;
            yield return null;
        }

        mgr.SetCutsceneMove(Vector2.zero, 0f, bypassCollisions);
    }

    private static Vector2 SteerAroundCourtyardObstacles(Vector2 pos, Vector2 desiredDir)
    {
        float probeDist = 0.75f;
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos + desiredDir * probeDist, 0.42f);
        bool blocked = false;
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger) continue;
            if (h.gameObject.name.Contains("Player")) continue;
            if (h.gameObject.name.Contains("Pembatas") || h.gameObject.name.Contains("Enemy")) continue;
            blocked = true;
            break;
        }
        if (!blocked) return desiredDir;

        Vector2 left = new Vector2(-desiredDir.y, desiredDir.x);
        Vector2 right = -left;
        Collider2D[] lHits = Physics2D.OverlapCircleAll(pos + (desiredDir * 0.5f + left * 0.8f).normalized * probeDist, 0.38f);
        Collider2D[] rHits = Physics2D.OverlapCircleAll(pos + (desiredDir * 0.5f + right * 0.8f).normalized * probeDist, 0.38f);

        int lCount = 0, rCount = 0;
        foreach (var h in lHits) if (h != null && !h.isTrigger && !h.gameObject.name.Contains("Player")) lCount++;
        foreach (var h in rHits) if (h != null && !h.isTrigger && !h.gameObject.name.Contains("Player")) rCount++;

        Vector2 side = lCount <= rCount ? left : right;
        return (desiredDir * 0.45f + side * 0.90f).normalized;
    }

    private void SpawnTouchAndDoorPurpleFlash(SpriteRenderer gateSr, Vector2 runeCenter, int gateSort)
    {
        // Kilatan tepat di titik tangan menyentuh lingkaran sihir
        Sprite glowSpr = GetOrCreateRadialGlowSprite();
        var touchFlashGo = new GameObject("VFX_GateTouchFlash");
        touchFlashGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
        touchFlashGo.transform.localScale = Vector3.one * 0.4f;
        var tfsr = touchFlashGo.AddComponent<SpriteRenderer>();
        tfsr.sprite = glowSpr;
        tfsr.color = new Color(0.95f, 0.65f, 1f, 1f);
        tfsr.sortingOrder = gateSort + 20;
        StartCoroutine(ScaleAndFadeDestroy(touchFlashGo, tfsr, 0.4f, 3.2f, 0.55f));

        // Cincin sihir berdenyut ungu terang di pintu
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var ringGo = new GameObject("VFX_GateRunePulse");
            ringGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
            ringGo.transform.localScale = Vector3.one * 0.16f;
            var rsr = ringGo.AddComponent<SpriteRenderer>();
            rsr.sprite = runicSpr;
            rsr.color = new Color(0.92f, 0.48f, 1f, 1f);
            rsr.sortingOrder = gateSort + 18;
            StartCoroutine(ScaleAndFadeDestroy(ringGo, rsr, 0.16f, 0.72f, 0.75f));
        }

        Sprite burstSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_burst");
        if (burstSpr != null)
        {
            var burstGo = new GameObject("VFX_GatePurpleBurst");
            burstGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
            burstGo.transform.localScale = Vector3.one * 0.65f;
            var bsr = burstGo.AddComponent<SpriteRenderer>();
            bsr.sprite = burstSpr;
            bsr.color = new Color(0.96f, 0.72f, 1f, 0.98f);
            bsr.sortingOrder = gateSort + 19;
            StartCoroutine(ScaleAndFadeDestroy(burstGo, bsr, 0.65f, 2.15f, 0.60f));
        }

        if (gateSr != null)
            StartCoroutine(FlashRendererPurple(gateSr, 0.75f));
    }

    private IEnumerator FlashRendererPurple(SpriteRenderer sr, float duration)
    {
        if (sr == null) yield break;
        Color baseCol = sr.color;
        float t = 0f;
        while (t < duration && sr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float pulse = Mathf.Sin(p * Mathf.PI);
            sr.color = Color.Lerp(baseCol, new Color(2.1f, 1.3f, 2.5f, 1f), pulse);
            yield return null;
        }
        if (sr != null) sr.color = baseCol;
    }

    private List<SpriteRenderer> IgniteCornerFires(List<Transform> cornerFires, Vector2 gatePos, int gateSort)
    {
        var list = new List<SpriteRenderer>();
        Sprite fireSpr = Resources.Load<Sprite>("UI/fire_glow") ?? GetOrCreateRadialGlowSprite();
        Sprite haloSpr = GetOrCreateRadialGlowSprite();

        foreach (Transform prop in cornerFires)
        {
            if (prop == null) continue;
            var propSr = prop.GetComponent<SpriteRenderer>();
            int baseOrder = propSr != null ? propSr.sortingOrder : 0;
            bool isTorch = prop.name.Contains("_Torch_");
            Vector3 flameLocal = isTorch ? new Vector3(0f, 0.42f, 0f) : new Vector3(0f, 0.88f, 0f);
            float targetScale = isTorch ? 1.05f : 1.55f;

            var flameGo = new GameObject("RitualCornerFire");
            flameGo.transform.SetParent(prop, false);
            flameGo.transform.localPosition = flameLocal;
            flameGo.transform.localScale = Vector3.zero;
            var fsr = flameGo.AddComponent<SpriteRenderer>();
            fsr.sprite = haloSpr;
            fsr.color = new Color(0.86f, 0.32f, 1f, 0.92f);
            int playerOrder = mgr != null ? mgr.PlayerSortOrder : 0;
            fsr.sortingOrder = Mathf.Max(baseOrder + 6, playerOrder + 6);

            var coreGo = new GameObject("Core");
            coreGo.transform.SetParent(flameGo.transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            coreGo.transform.localScale = Vector3.one * 0.56f;
            var csr = coreGo.AddComponent<SpriteRenderer>();
            csr.sprite = fireSpr;
            csr.color = new Color(1f, 0.78f, 1f, 0.98f);
            csr.sortingOrder = fsr.sortingOrder + 1;

            StartCoroutine(ScaleTransformRoutine(flameGo.transform, 0.05f, targetScale, 0.30f));
            list.Add(fsr);
            list.Add(csr);
        }

        // Tambah dua suluh api pilar tepat di samping kiri & kanan gerbang
        foreach (float offsetX in new[] { -1.65f, 1.65f })
        {
            var pillarGo = new GameObject("GatePillarFlame");
            pillarGo.transform.position = new Vector3(gatePos.x + offsetX, gatePos.y + 1.25f, 0f);
            pillarGo.transform.localScale = Vector3.zero;
            var psr = pillarGo.AddComponent<SpriteRenderer>();
            psr.sprite = haloSpr;
            psr.color = new Color(0.92f, 0.36f, 1f, 0.95f);
            psr.sortingOrder = gateSort + 12;
            StartCoroutine(ScaleTransformRoutine(pillarGo.transform, 0.05f, 1.35f, 0.28f));
            list.Add(psr);
        }

        return list;
    }

    private IEnumerator AnimateCornerFlamesLoop(List<SpriteRenderer> flames)
    {
        float phase = 0f;
        while (keepPortalFXAlive)
        {
            phase += Time.deltaTime;
            for (int i = 0; i < flames.Count; i++)
            {
                var sr = flames[i];
                if (sr == null) continue;
                float f = 0.85f + 0.22f * Mathf.Sin(phase * 11f + i * 1.1f);
                Color c = sr.color;
                c.a = Mathf.Clamp(0.75f + 0.25f * Mathf.Cos(phase * 9f + i * 0.7f), 0.65f, 1f);
                sr.color = c;
                if (sr.transform.parent != null && sr.gameObject.name == "Core")
                    sr.transform.localScale = new Vector3(0.56f * f, 0.62f * f, 1f);
            }
            yield return null;
        }
    }

    private List<Transform> IgniteGargoyleRedEyes(Transform gargoyleL, Transform gargoyleR)
    {
        var eyeRoots = new List<Transform>();
        Sprite haloSpr = GetOrCreateRadialGlowSprite();

        // Posisi piksel tepat dari statue_gargoyle_l.png & statue_gargoyle_r.png (315x349 @ 100 PPU, pivot y=0.08)
        SpawnPairForStatue(gargoyleL, new Vector2(-0.105f, 2.396f), new Vector2(0.085f, 2.396f), new Vector2(22.625f, 5.75f), haloSpr, eyeRoots);
        SpawnPairForStatue(gargoyleR, new Vector2(-0.085f, 2.396f), new Vector2(0.105f, 2.396f), new Vector2(29.95f, 5.75f),  haloSpr, eyeRoots);
        return eyeRoots;
    }

    private void SpawnPairForStatue(
        Transform statueTr,
        Vector2 leftEyeLocal,
        Vector2 rightEyeLocal,
        Vector2 fallbackWorldPos,
        Sprite haloSpr,
        List<Transform> eyeRoots)
    {
        int order = (mgr != null ? mgr.PlayerSortOrder : 0) + 12;
        if (statueTr != null)
        {
            var ssr = statueTr.GetComponent<SpriteRenderer>();
            if (ssr != null) order = Mathf.Max(ssr.sortingOrder + 10, order);
        }

        foreach (Vector2 eyeLocal in new[] { leftEyeLocal, rightEyeLocal })
        {
            var eyeGo = new GameObject("DemonEye_RedGlow");
            if (statueTr != null)
            {
                eyeGo.transform.SetParent(statueTr, false);
                eyeGo.transform.localPosition = new Vector3(eyeLocal.x, eyeLocal.y, 0f);
            }
            else
            {
                eyeGo.transform.position = new Vector3(fallbackWorldPos.x + eyeLocal.x * 0.8f, fallbackWorldPos.y + eyeLocal.y * 0.8f, 0f);
            }
            eyeGo.transform.localScale = Vector3.zero;

            var bloomSr = eyeGo.AddComponent<SpriteRenderer>();
            bloomSr.sprite = haloSpr;
            bloomSr.color = new Color(1f, 0.06f, 0.12f, 0.94f);
            bloomSr.sortingOrder = order;

            var coreGo = new GameObject("EyePupil");
            coreGo.transform.SetParent(eyeGo.transform, false);
            coreGo.transform.localPosition = Vector3.zero;
            coreGo.transform.localScale = Vector3.one * 0.34f;
            var coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = haloSpr;
            coreSr.color = new Color(1f, 0.36f, 0.28f, 1f);
            coreSr.sortingOrder = order + 1;

            StartCoroutine(ScaleTransformRoutine(eyeGo.transform, 0.05f, 0.55f, 0.22f));
            eyeRoots.Add(eyeGo.transform);
        }
    }

    private IEnumerator AnimateDemonRedEyesLoop(List<Transform> eyeRoots)
    {
        yield return new WaitForSeconds(0.24f);
        float t = 0f;
        while (keepPortalFXAlive)
        {
            t += Time.deltaTime;
            float s = 0.52f + 0.10f * Mathf.Sin(t * 7.5f);
            foreach (var tr in eyeRoots)
            {
                if (tr != null) tr.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }
    }

    private void OpenSwirlingPortalAtGate(Transform gateTr, SpriteRenderer gateSr, Vector2 gatePos, int gateSort)
    {
        // Ubah gerbang besi menjadi lengkungan portal terbuka
        Sprite portalArchSpr = Resources.Load<Sprite>("Stage1/NewEnv/portal_arch_purple")
                            ?? Resources.Load<Sprite>("Stage1/NewEnv/gate_skull_portal");
        if (gateTr != null && gateSr != null && portalArchSpr != null)
        {
            gateSr.sprite = portalArchSpr;
            gateSr.color = Color.white;
            gateTr.localScale = new Vector3(1.12f, 0.92f, 1f);
            StartCoroutine(FlashRendererPurple(gateSr, 0.55f));
        }

        Vector3 vortexCenter = new Vector3(gatePos.x, gatePos.y + 1.38f, 0f);

        // 1. Lingkaran sihir di lantai mulut portal (berputar lambat)
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var floorRune = new GameObject("Portal_FloorRunicCircle");
            floorRune.transform.position = new Vector3(gatePos.x, gatePos.y + 0.16f, 0f);
            floorRune.transform.localScale = Vector3.zero;
            var sr = floorRune.AddComponent<SpriteRenderer>();
            sr.sprite = runicSpr;
            sr.color = new Color(0.90f, 0.45f, 1f, 0.92f);
            sr.sortingOrder = gateSort + 4;
            StartCoroutine(ScaleTransformRoutine(floorRune.transform, 0.05f, 0.46f, 0.35f));
            StartCoroutine(SpinObjectForever(floorRune.transform, 60f));
        }

        // 2. Kolom energi gerbang vertikal
        Sprite gateBeamSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_gate");
        if (gateBeamSpr != null)
        {
            var beam = new GameObject("Portal_EnergyBeam");
            beam.transform.position = new Vector3(gatePos.x, gatePos.y + 0.25f, 0f);
            beam.transform.localScale = new Vector3(0.95f, 0f, 1f);
            var bsr = beam.AddComponent<SpriteRenderer>();
            bsr.sprite = gateBeamSpr;
            bsr.color = new Color(0.94f, 0.58f, 1f, 0.85f);
            bsr.sortingOrder = gateSort + 6;
            StartCoroutine(ScaleVectorRoutine(beam.transform, new Vector3(0.95f, 0.05f, 1f), new Vector3(0.95f, 0.92f, 1f), 0.35f));
        }

        // 3. Pusaran portal utama berputar kencang ("muter-muter") + inti putar berlawanan arah
        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        if (vortexSpr != null)
        {
            var outerVortex = new GameObject("Portal_OuterVortex");
            outerVortex.transform.position = vortexCenter;
            outerVortex.transform.localScale = Vector3.zero;
            var ovsr = outerVortex.AddComponent<SpriteRenderer>();
            ovsr.sprite = vortexSpr;
            ovsr.color = new Color(0.95f, 0.55f, 1f, 0.96f);
            ovsr.sortingOrder = gateSort + 10;
            StartCoroutine(ScaleVectorRoutine(outerVortex.transform, Vector3.zero, new Vector3(1.12f, 1.38f, 1f), 0.38f));
            StartCoroutine(SpinAndPulsePortal(outerVortex.transform, -280f, new Vector3(1.12f, 1.38f, 1f)));

            var innerVortex = new GameObject("Portal_InnerVortex");
            innerVortex.transform.position = vortexCenter;
            innerVortex.transform.localScale = Vector3.zero;
            var ivsr = innerVortex.AddComponent<SpriteRenderer>();
            ivsr.sprite = vortexSpr;
            ivsr.color = new Color(1f, 0.88f, 1f, 0.94f);
            ivsr.sortingOrder = gateSort + 11;
            StartCoroutine(ScaleVectorRoutine(innerVortex.transform, Vector3.zero, new Vector3(0.68f, 0.86f, 1f), 0.42f));
            StartCoroutine(SpinAndPulsePortal(innerVortex.transform, 215f, new Vector3(0.68f, 0.86f, 1f)));
        }

        StartCoroutine(SpawnPortalSwirlMotes(vortexCenter, gateSort + 12));
    }

    private IEnumerator SpinObjectForever(Transform tr, float degPerSec)
    {
        while (keepPortalFXAlive && tr != null)
        {
            tr.Rotate(0f, 0f, degPerSec * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator SpinAndPulsePortal(Transform tr, float degPerSec, Vector3 baseScale)
    {
        yield return new WaitForSeconds(0.42f);
        float t = 0f;
        while (keepPortalFXAlive && tr != null)
        {
            t += Time.deltaTime;
            tr.Rotate(0f, 0f, degPerSec * Time.deltaTime);
            float pulse = 1f + 0.08f * Mathf.Sin(t * 5.2f);
            tr.localScale = baseScale * pulse;
            yield return null;
        }
    }

    private IEnumerator SpawnPortalSwirlMotes(Vector3 center, int sortOrder)
    {
        Sprite glowSpr = GetOrCreateRadialGlowSprite();
        while (keepPortalFXAlive)
        {
            var moteGo = new GameObject("PortalSwirlMote");
            var sr = moteGo.AddComponent<SpriteRenderer>();
            sr.sprite = glowSpr;
            sr.color = new Color(0.92f, 0.68f, 1f, 0.95f);
            sr.sortingOrder = sortOrder;
            StartCoroutine(SwirlMoteInward(moteGo.transform, sr, center, UnityEngine.Random.Range(0f, Mathf.PI * 2f)));
            yield return new WaitForSeconds(0.09f);
        }
    }

    private IEnumerator SwirlMoteInward(Transform tr, SpriteRenderer sr, Vector3 center, float startAng)
    {
        float dur = 0.72f;
        float t = 0f;
        while (t < dur && tr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float r = Mathf.Lerp(1.65f, 0.05f, p);
            float ang = startAng + p * 5.2f;
            tr.position = center + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 1.15f, 0f);
            float s = Mathf.Lerp(0.22f, 0.05f, p);
            tr.localScale = new Vector3(s, s, 1f);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = (1f - p) * 0.95f;
                sr.color = c;
            }
            yield return null;
        }
        if (tr != null) Destroy(tr.gameObject);
    }

    private IEnumerator AbsorbAetherIntoPortal(Vector2 portalCore)
    {
        if (playerTr == null || mgr == null) yield break;

        mgr.SuspendProceduralVisualsForCutscene(true);
        SpriteRenderer psr = mgr.playerSpriteRenderer ?? playerTr.GetComponent<SpriteRenderer>();
        Transform shadowTr = playerTr.Find("Shadow");
        SpriteRenderer shadowSr = shadowTr != null ? shadowTr.GetComponent<SpriteRenderer>() : null;
        Color baseColor = psr != null ? psr.color : Color.white;
        Vector3 startPos = playerTr.position;
        Vector3 endPos = new Vector3(portalCore.x, portalCore.y, 0f);

        float dur = 0.78f;
        float t = 0f;
        while (t < dur && playerTr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = p * p;

            playerTr.position = Vector3.Lerp(startPos, endPos, ease);
            playerTr.localRotation = Quaternion.Euler(0f, 0f, ease * 260f);
            float sc = Mathf.Lerp(1f, 0.04f, ease);
            playerTr.localScale = new Vector3(sc, sc, 1f);

            if (psr != null)
            {
                Color glow = Color.Lerp(baseColor, new Color(0.95f, 0.75f, 1f, 1f), Mathf.Min(1f, p * 1.5f));
                glow.a = 1f - ease;
                psr.color = glow;
            }
            if (shadowSr != null)
            {
                Color scCol = shadowSr.color;
                scCol.a = Mathf.Lerp(0.85f, 0f, Mathf.Min(1f, p * 2f));
                shadowSr.color = scCol;
            }
            yield return null;
        }

        if (psr != null) psr.enabled = false;
        if (shadowSr != null) shadowSr.enabled = false;

        PlayCutsceneSound("Audio/star_all", 1.0f);
        mgr.ShowZoneBurstFX(portalCore);
        mgr.CameraShake(0.22f, 0.18f);
    }

    private void BuildGameCompletedPanel()
    {
        if (gameCompletedRoot != null) { gameCompletedRoot.SetActive(true); return; }
        var canvasGo = GameObject.Find("Canvas_HUD");
        if (canvasGo == null) return;

        gameCompletedRoot = new GameObject("Panel_GameCompleted", typeof(RectTransform), typeof(Image));
        gameCompletedRoot.transform.SetParent(canvasGo.transform, false);
        var rt = gameCompletedRoot.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(480f, 260f);
        gameCompletedRoot.GetComponent<Image>().color = new Color(0.07f, 0.04f, 0.15f, 0.94f);
        var outl = gameCompletedRoot.AddComponent<Outline>();
        outl.effectColor = new Color(0.88f, 0.48f, 1f, 1f);
        outl.effectDistance = new Vector2(2f, -2f);

        var tGo = new GameObject("Txt_GameCompletedTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGo.transform.SetParent(gameCompletedRoot.transform, false);
        var trt = tGo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.62f); trt.anchorMax = new Vector2(1f, 0.92f);
        trt.offsetMin = new Vector2(20f, 0f); trt.offsetMax = new Vector2(-20f, 0f);
        var tmp = tGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "GAME SELESAI!\nPORTAL DIMENSI TERBUKA";
        tmp.fontSize = 24f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.88f, 0.42f, 1f);

        var sGo = new GameObject("Txt_GameCompletedStats", typeof(RectTransform), typeof(TextMeshProUGUI));
        sGo.transform.SetParent(gameCompletedRoot.transform, false);
        var srt = sGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0.36f); srt.anchorMax = new Vector2(1f, 0.60f);
        srt.offsetMin = new Vector2(20f, 0f); srt.offsetMax = new Vector2(-20f, 0f);
        var stmp = sGo.GetComponent<TextMeshProUGUI>();
        int lv = mgr != null ? mgr.CurrentLevel : 1;
        int xp = mgr != null ? mgr.CurrentXp : 0;
        int req = mgr != null ? mgr.GetRequiredXpForNextLevel() : 500;
        int kills = mgr != null ? mgr.KillCount : 0;
        stmp.text = $"Level {lv}  •  XP {xp}/{req}  •  Musuh Dikalahkan: {kills}";
        stmp.fontSize = 15f;
        stmp.fontStyle = FontStyles.Bold;
        stmp.alignment = TextAlignmentOptions.Center;
        stmp.color = new Color(0.90f, 0.84f, 1f, 1f);

        CreateEndingButton(gameCompletedRoot.transform, "MAIN LAGI", new Vector2(-102f, -68f),
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        CreateEndingButton(gameCompletedRoot.transform, "MAIN MENU", new Vector2(102f, -68f),
            () => SceneManager.LoadScene("Main Menu"));
    }

    private static void CreateEndingButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var bGo = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        bGo.transform.SetParent(parent, false);
        var brt = bGo.GetComponent<RectTransform>();
        brt.sizeDelta = new Vector2(168f, 44f);
        brt.anchoredPosition = pos;
        bGo.GetComponent<Image>().color = new Color(0.45f, 0.20f, 0.78f, 1f);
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

    private static Transform FindMapPropsRoot()
    {
        var props = GameObject.Find("MapProps_Auto");
        return props != null ? props.transform : null;
    }

    private static Transform FindPropByName(Transform mapProps, string propName)
    {
        if (mapProps != null)
        {
            Transform found = mapProps.Find(propName);
            if (found != null) return found;
        }
        var go = GameObject.Find(propName);
        return go != null ? go.transform : null;
    }

    private static List<Transform> CollectCourtyardFireProps(Transform mapProps)
    {
        var list = new List<Transform>();
        if (mapProps != null)
        {
            for (int i = 0; i < mapProps.childCount; i++)
            {
                Transform ch = mapProps.GetChild(i);
                if (ch.name.StartsWith("A6_Brazier_") || ch.name.StartsWith("A6_Torch_"))
                    list.Add(ch);
            }
        }
        return list;
    }

    private void PlayCutsceneSound(string resourcePath, float volume)
    {
        if (cutsceneAudioSource == null)
        {
            cutsceneAudioSource = gameObject.AddComponent<AudioSource>();
            cutsceneAudioSource.playOnAwake = false;
        }
        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip != null)
            cutsceneAudioSource.PlayOneShot(clip, volume);
    }

    private Sprite GetOrCreateRadialGlowSprite()
    {
        if (radialGlowSprite != null) return radialGlowSprite;
        const int sz = 48;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[sz * sz];
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (1.25f - 0.25f * r);
                pixels[y * sz + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        radialGlowSprite = Sprite.Create(tex, new Rect(0f, 0f, sz, sz), new Vector2(0.5f, 0.5f), 48f);
        return radialGlowSprite;
    }

    private IEnumerator ScaleTransformRoutine(Transform tr, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration && tr != null)
        {
            t += Time.deltaTime;
            float s = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            tr.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if (tr != null) tr.localScale = new Vector3(to, to, 1f);
    }

    private IEnumerator ScaleVectorRoutine(Transform tr, Vector3 from, Vector3 to, float duration)
    {
        float t = 0f;
        while (t < duration && tr != null)
        {
            t += Time.deltaTime;
            tr.localScale = Vector3.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        if (tr != null) tr.localScale = to;
    }

    private IEnumerator ScaleAndFadeDestroy(GameObject go, SpriteRenderer sr, float fromScale, float toScale, float duration)
    {
        float t = 0f;
        Color baseCol = sr != null ? sr.color : Color.white;
        while (t < duration && go != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duration);
            float sc = Mathf.Lerp(fromScale, toScale, p);
            go.transform.localScale = new Vector3(sc, sc, 1f);
            if (sr != null)
            {
                Color c = baseCol;
                c.a = Mathf.Lerp(baseCol.a, 0f, p);
                sr.color = c;
            }
            yield return null;
        }
        if (go != null) Destroy(go);
    }
}
