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
    private bool keepEntrancePortalAlive = false;
    private bool isStorySequencePlaying = false;

    private void Start()
    {
        mgr = GameSceneManager.Instance ?? FindObjectOfType<GameSceneManager>();
        var p = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
        if (p != null) playerTr = p.transform;

        // Mulai Stage 1 dengan Basic Attack saja (tidak langsung OP!)
        if (mgr != null)
            mgr.ApplyStoryProgressionLocks(true, false, false, false);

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
        SpawnEntrancePortalAmbientFX();

        if (PlayerPrefs.GetInt(Stage1PrologueController.EnteredFromProloguePrefKey, 0) == 1)
        {
            PlayerPrefs.DeleteKey(Stage1PrologueController.EnteredFromProloguePrefKey);
            PlayerPrefs.Save();
            StartCoroutine(EmergenceFromPortalRoutine());
        }
        else
        {
            StartCoroutine(Stage1ArrivalDialogueRoutine());
        }
    }

    private void OnDisable()
    {
        keepPortalFXAlive = false;
        keepEntrancePortalAlive = false;
        if (activeWaveSpawnRoutine != null)
        {
            StopCoroutine(activeWaveSpawnRoutine);
            activeWaveSpawnRoutine = null;
        }
    }

    private void SpawnEntrancePortalAmbientFX()
    {
        Transform mapProps = FindMapPropsRoot();
        Transform archTr = FindPropByName(mapProps, "A1_PortalArch_003");
        if (archTr == null) return;

        var archSr = archTr.GetComponent<SpriteRenderer>();
        int archSort = archSr != null ? archSr.sortingOrder : 11;
        Vector3 archPos = archTr.position;
        Vector3 vortexCenter = new Vector3(archPos.x, archPos.y + 1.50f, 0f);

        keepEntrancePortalAlive = true;
        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        if (vortexSpr != null)
        {
            var swirlGo = new GameObject("EntrancePortal_AmbientSwirl");
            swirlGo.transform.position = vortexCenter;
            swirlGo.transform.localScale = new Vector3(0.88f, 1.15f, 1f);
            var ssr = swirlGo.AddComponent<SpriteRenderer>();
            ssr.sprite = vortexSpr;
            ssr.color = new Color(0.92f, 0.56f, 1f, 0.45f);
            ssr.sortingOrder = archSort + 1;
            StartCoroutine(SpinEntrancePortalForever(swirlGo.transform, -185f));
        }
    }

    private IEnumerator SpinEntrancePortalForever(Transform tr, float degPerSec)
    {
        while (keepEntrancePortalAlive && tr != null)
        {
            tr.Rotate(0f, 0f, degPerSec * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator EmergenceFromPortalRoutine()
    {
        if (mgr == null || playerTr == null) yield break;

        Transform mapProps = FindMapPropsRoot();
        Transform archTr = FindPropByName(mapProps, "A1_PortalArch_003");
        Vector2 archPos = archTr != null ? (Vector2)archTr.position : new Vector2(-46.3f, -0.55f);
        Vector3 emergeStart = new Vector3(archPos.x + 0.15f, archPos.y, 0f);
        Vector2 arriveSpot = new Vector2(-42.5f, -0.55f);

        playerTr.position = emergeStart;
        mgr.BeginEndingCutscene();
        mgr.SetCutsceneFacing(Vector2.right);
        mgr.SetCutsceneCamera(new Vector2(-43.6f, -0.55f), 5.8f);
        UpdateObjectiveText("Keluar dari Portal Dimensi...");

        // Overlay gelap ungu yang memudar mulus saat Aether melangkah keluar dari portal masuk Stage 1
        Image fadeOverlay = null;
        var canvasGo = GameObject.Find("Canvas_HUD");
        if (canvasGo != null)
        {
            var fadeGo = new GameObject("GameScene_PortalArriveFade", typeof(RectTransform), typeof(Image));
            fadeGo.transform.SetParent(canvasGo.transform, false);
            fadeGo.transform.SetAsLastSibling();
            var rt = fadeGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            fadeOverlay = fadeGo.GetComponent<Image>();
            fadeOverlay.color = new Color(0.05f, 0.02f, 0.10f, 1f);
            fadeOverlay.raycastTarget = false;
        }

        PlayCutsceneSound("Audio/star_1", 0.85f);

        // Pudarkan layar bersamaan dengan langkah keluar tenang dari dalam lengkungan portal
        if (fadeOverlay != null)
            StartCoroutine(FadeOutArriveOverlay(fadeOverlay, 0.55f));

        yield return new WaitForSeconds(0.15f);
        yield return AutoWalkAetherTo(arriveSpot, 0.42f, true, 3.2f, easeSpeed: true);

        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.right);
        mgr.EndCutsceneControl();
        yield return Stage1ArrivalDialogueRoutine();
    }

    private IEnumerator Stage1ArrivalDialogueRoutine()
    {
        isStorySequencePlaying = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Wilayah Terkutuk... Udara di sini penuh bau abu dan penyesalan yang tak pernah dikubur.",
                "Stage1/aether_pixel_portrait",
                "Chapter 1 — Pintu Masuk Makam Terkutuk",
                new Color(0.55f, 0.28f, 0.92f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Untuk saat ini baru tebasan dasarku yang kembali. Jurus bayangan lainnya masih tersegel... biar pertempuran di depan yang membangunkannya.",
                "Stage1/aether_pixel_portrait",
                "Kekuatan Terbuka Bertahap",
                new Color(0.55f, 0.28f, 0.92f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f)
        }, mgr, manageCutsceneControl: true);

        UpdateObjectiveText("Masuki Ruined Graveyard untuk memicu Wave 1");
        isStorySequencePlaying = false;
    }

    private static IEnumerator FadeOutArriveOverlay(Image fadeImg, float duration)
    {
        float t = 0f;
        while (t < duration && fadeImg != null)
        {
            t += Time.deltaTime;
            fadeImg.color = new Color(0.05f, 0.02f, 0.10f, 1f - Mathf.Clamp01(t / duration));
            yield return null;
        }
        if (fadeImg != null) Destroy(fadeImg.gameObject);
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

        if (!isStorySequencePlaying)
        {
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
        if (progressStage != 0) return;
        progressStage = 1;
        StartCoroutine(Wave1IntroAndStartRoutine());
    }

    private void TriggerWave2()
    {
        if (progressStage != 2) return;
        progressStage = 3;
        StartCoroutine(Wave2IntroAndStartRoutine());
    }

    private void TriggerWave3()
    {
        if (progressStage != 4) return;
        progressStage = 5;
        StartCoroutine(Wave3IntroAndStartRoutine());
    }

    private IEnumerator Wave1IntroAndStartRoutine()
    {
        isStorySequencePlaying = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Kuburan ini menolak tenang... Bahkan tulang-belulang pun dipaksa bangkit untuk menjaga sesuatu yang sudah lama mati.",
                "Stage1/aether_pixel_portrait",
                "Ruined Graveyard — Gelombang 1",
                new Color(0.65f, 0.30f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Majulah. Aku akan mengembalikan istirahat kalian dengan pedangku.",
                "Stage1/aether_pixel_portrait",
                "Ruined Graveyard",
                new Color(0.65f, 0.30f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.92f)
        }, mgr, manageCutsceneControl: true);

        isStorySequencePlaying = false;
        StartTimedWave(1, GraveyardSkeletonSpawns, true, "PEMBATAS 1 AKTIF! Gunakan Void Slash [Spasi / J] sapu Skeleton!");
    }

    private IEnumerator Wave2IntroAndStartRoutine()
    {
        isStorySequencePlaying = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "ELORA (GEMA INGATAN)",
                "\"Kak Aether! Kalau nanti istananya sudah tua, kita masih bakal lari-larian di taman kayak gini terus, kan?\"",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Kilas Balik — Rumah Desa yang Runtuh",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_running",
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Rumah-rumah ini hancur bukan karena waktu... tapi karena tak ada yang cukup kuat menahannya. Aku tidak akan kalah dua kali.",
                "Stage1/aether_pixel_portrait",
                "Dark Forest & Ruined Village",
                new Color(0.62f, 0.28f, 0.94f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f)
        }, mgr, manageCutsceneControl: true);

        isStorySequencePlaying = false;
        StartTimedWave(3, ForestSkeletonSpawns, false, "PEMBATAS 2 AKTIF! Padukan Void Slash & Shadow Step [A / 1]!");
    }

    private IEnumerator Wave3IntroAndStartRoutine()
    {
        isStorySequencePlaying = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Halaman benteng terakhir... Di balik gerbang besi itu, malam kehancuran Asteria meninggalkan gema terdalamnya.",
                "Stage1/aether_pixel_portrait",
                "Castle Courtyard — Gelombang Terakhir",
                new Color(0.85f, 0.30f, 0.72f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Satu kedipan, tiga tebasan. Karena di dunia yang sudah mati—<color=#E2B8FF>berkedip terlalu lama artinya ikut mati!</color>",
                "Stage1/aether_pixel_portrait",
                "Kebangkitan Jurus Pamungkas",
                new Color(0.95f, 0.38f, 1f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.95f)
        }, mgr, manageCutsceneControl: true);

        mgr?.UnlockSkillSlot(3, "JURUS PAMUNGKAS TERBUKA: SHADOW BLITZ [D / E / 3]");
        isStorySequencePlaying = false;
        StartTimedWave(5, CourtyardSkeletonSpawns, false, "GELOMBANG TERAKHIR! Gunakan Shadow Blitz [D / E / 3]!");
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
            StartCoroutine(Wave1ClearedAwakenSkill1Routine());
        }
        else if (progressStage == 3)
        {
            progressStage = 4;
            UnlockBarrier(barrier2, "PEMBATAS 2 TERBUKA! Seberangi Jembatan ke Castle Courtyard!");
            StartCoroutine(Wave2ClearedAwakenSkill2Routine());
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

        // 1. Jalankan Aether perlahan dengan jalur melengkung yang natural menuju gerbang lingkaran sihir
        yield return AutoWalkNaturalToGate(gatePos);
        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.up);

        // 2. Animasi 4 detik: Aether melangkah & mengangkat tangan menyentuh tembok/lingkaran sihir -> kilatan ungu -> api menyala -> mata patung merah -> efek portal muncul
        Vector2 runeCenter = new Vector2(gatePos.x, gatePos.y + 1.32f);
        keepPortalFXAlive = true;
        yield return RunMagicCircleOpeningRitualRoutine(gatePos, runeCenter, gateSr, gateSort, cornerFires, gargoyleLTr, gargoyleRTr);

        // 3. Saat segel portal mulai menyala terbuka (tanpa ledakan!), Aether melangkah menghindar ke belakang lalu portal terbuka penuh
        UpdateObjectiveText("Segel gerbang terlepas — Aether menghindar ke belakang...");
        PlayCutsceneSound("Audio/star_3", 0.92f);
        PlayCutsceneSound("PlayerAudio/skill_2_dash_bayangan", 0.78f);
        SpawnPortalAwakeningAura(runeCenter, gateSort);

        // Perlebar sedikit bingkai kamera agar Aether yang melangkah mundur dan portal terbuka terlihat utuh
        mgr.SetCutsceneCamera(new Vector2(gatePos.x, gatePos.y - 0.16f), 4.88f);

        yield return EvadeStepBackAndOpenPortalRoutine(gateTr, gateSr, gatePos, runeCenter, gateSort);

        mgr.ShowSkillBanner("PORTAL DIMENSI TERBUKA!");
        UpdateObjectiveText("Portal terbuka — Aether berjalan masuk dengan tenang...");
        yield return new WaitForSeconds(0.85f);

        // 4. Aether berjalan tenang masuk otomatis ke dalam portal berputar tanpa input pemain
        var portalYs = playerTr != null ? playerTr.GetComponent<YSortSprite>() : null;
        if (portalYs != null) portalYs.Configure(0f, 20, true);
        mgr.SetCutsceneFacing(Vector2.up);
        mgr.SetCutsceneCamera(new Vector2(gatePos.x, gatePos.y + 0.18f), 4.55f);
        Vector2 portalMouth = new Vector2(gatePos.x, gatePos.y + 0.80f);
        yield return AutoWalkAetherTo(portalMouth, 0.31f, true, 7.5f, easeSpeed: true);
        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.up);

        yield return AbsorbAetherIntoPortal(new Vector2(gatePos.x, gatePos.y + 1.38f));

        yield return new WaitForSeconds(0.85f);

        // 7. Penutup Cerita Chapter 1
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Gerbangnya terbuka... Udara di balik portal ini dingin—persis seperti malam kehancuran Istana Asteria.",
                "Stage1/aether_pixel_portrait",
                "Akhir Chapter 1",
                new Color(0.65f, 0.35f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Elora... entah kau menunggu di ujung bara ini atau hanya tersisa gema—aku datang bukan untuk mengulang masa lalu. <color=#FFE08A>Aku datang untuk menuliskan akhirnya.</color>",
                "Stage1/aether_pixel_portrait",
                "Echoes of the Last Flame",
                new Color(0.95f, 0.72f, 0.32f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.92f)
        });

        progressStage = 8;
        UpdateObjectiveText("CHAPTER 1 SELESAI! Portal Dimensi terbuka menuju bab berikutnya...");
        BuildGameCompletedPanel();
    }

    private IEnumerator Wave1ClearedAwakenSkill1Routine()
    {
        isStorySequencePlaying = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "\"Kalau aku terlambat satu langkah saja... aku takkan sempat menggenggam tanganmu lagi.\"",
                "Story/Childhood/Chars/aether_kid_expr_pain",
                "Kilas Balik — Gema Ketakutan",
                new Color(0.55f, 0.35f, 0.92f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.12f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Aku belajar melangkah secepat bayangan—<color=#D8B4FE>bukan untuk mengejar masa depan, tapi supaya masa lalu tidak sempat menyentuh punggungku.</color>",
                "Stage1/aether_pixel_portrait",
                "Kebangkitan Skill 1",
                new Color(0.72f, 0.38f, 1f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.92f)
        }, mgr, manageCutsceneControl: true);

        mgr?.UnlockSkillSlot(1, "KEKUATAN TERBUKA: SHADOW STEP [A / 1]");
        UpdateObjectiveText("Skill 1 Terbuka! Masuki Dark Forest untuk Wave 2");
        isStorySequencePlaying = false;
    }

    private IEnumerator Wave2ClearedAwakenSkill2Routine()
    {
        isStorySequencePlaying = true;
        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Dulu aku yang terikat oleh rasa takut, berlutut di depan kehancuran tanpa bisa berbuat apa-apa.",
                "Stage1/aether_pixel_portrait",
                "Kebangkitan Skill 2",
                new Color(0.68f, 0.32f, 0.95f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Sekarang... <color=#D8B4FE>biar ketakutan itu yang mengikat langkah mereka ke tanah!</color>",
                "Stage1/aether_pixel_portrait",
                "Dark Bind Bangkit",
                new Color(0.82f, 0.42f, 1f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.94f)
        }, mgr, manageCutsceneControl: true);

        mgr?.UnlockSkillSlot(2, "KEKUATAN TERBUKA: DARK BIND [S / 2]");
        UpdateObjectiveText("Skill 2 Terbuka! Seberangi Jembatan menuju Castle Courtyard");
        isStorySequencePlaying = false;
    }

    private void SpawnPortalAwakeningAura(Vector2 runeCenter, int gateSort)
    {
        // Cahaya pembuka portal yang tenang & mistis (tanpa ledakan / burst)
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        Sprite glowSpr = GetOrCreateRadialGlowSprite();

        if (runicSpr != null)
        {
            var ringGo = new GameObject("VFX_PortalAwakeningRing");
            ringGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
            var wsr = ringGo.AddComponent<SpriteRenderer>();
            wsr.sprite = runicSpr;
            wsr.color = new Color(0.95f, 0.65f, 1f, 0.72f);
            wsr.sortingOrder = gateSort + 6;
            StartCoroutine(ScaleAndFadeDestroy(ringGo, wsr, 0.18f, 0.62f, 0.65f));
        }

        var auraGo = new GameObject("VFX_PortalAwakeningAura");
        auraGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
        var fsr = auraGo.AddComponent<SpriteRenderer>();
        fsr.sprite = glowSpr;
        fsr.color = new Color(0.85f, 0.48f, 1f, 0.56f);
        fsr.sortingOrder = gateSort + 5;
        StartCoroutine(ScaleAndFadeDestroy(auraGo, fsr, 0.45f, 1.55f, 0.65f));
    }

    private IEnumerator EvadeStepBackAndOpenPortalRoutine(
        Transform gateTr,
        SpriteRenderer gateSr,
        Vector2 gatePos,
        Vector2 runeCenter,
        int gateSort)
    {
        if (playerTr == null || mgr == null)
        {
            OpenSwirlingPortalAtGate(gateTr, gateSr, gatePos, gateSort);
            yield break;
        }

        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.up);
        mgr.SuspendProceduralVisualsForCutscene(true);

        SpriteRenderer psr = mgr.playerSpriteRenderer ?? playerTr.GetComponent<SpriteRenderer>();
        Transform shadowTr = playerTr.Find("Shadow");
        Vector3 shadowBasePos = shadowTr != null ? shadowTr.localPosition : new Vector3(0f, -0.05f, 0f);
        Vector3 shadowBaseScale = shadowTr != null ? shadowTr.localScale : Vector3.one;

        Vector3 startPos = playerTr.position;
        Vector3 safeBackPos = new Vector3(gatePos.x, gatePos.y - 1.58f, startPos.z);

        // Efek debu pijakan saat Aether tiba-tiba melompat mundur menghindari letusan portal
        SpawnBackstepDustBurst(startPos, mgr.PlayerSortOrder);

        bool portalOpened = false;
        bool ghost1 = false;
        bool ghost2 = false;
        float dur = 0.36f;
        float t = 0f;

        while (t < dur && playerTr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);

            // Kurva cepat di awal lalu mereda mantap saat mendarat ("ngehindar ke belakang")
            float hopX = 1f - Mathf.Pow(1f - p, 2.5f);
            float liftY = Mathf.Sin(p * Mathf.PI) * 0.16f;

            Vector3 groundPos = Vector3.Lerp(startPos, safeBackPos, hopX);
            playerTr.position = groundPos + new Vector3(0f, liftY, 0f);

            // Tetap menghadap gerbang (punggung ke kamera, bukan berbalik!) dengan kompresi lompatan reaktif
            if (p < 0.18f)
            {
                float c = p / 0.18f;
                playerTr.localScale = Vector3.Lerp(new Vector3(1.07f, 0.90f, 1f), new Vector3(0.95f, 1.07f, 1f), c);
            }
            else if (p < 0.78f)
            {
                playerTr.localScale = new Vector3(0.95f, 1.06f, 1f);
            }
            else
            {
                float l = (p - 0.78f) / 0.22f;
                playerTr.localScale = Vector3.Lerp(new Vector3(1.06f, 0.92f, 1f), Vector3.one, l);
            }
            playerTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI) * 2.2f);

            if (shadowTr != null)
            {
                shadowTr.localPosition = shadowBasePos + new Vector3(0f, -liftY, 0f);
                float shScale = 1f - Mathf.Sin(p * Mathf.PI) * 0.18f;
                shadowTr.localScale = shadowBaseScale * shScale;
            }

            // Bayangan kilat ungu saat mundur cepat
            if (!ghost1 && p >= 0.20f)
            {
                ghost1 = true;
                SpawnBackstepAfterimage(psr, playerTr.position, mgr.PlayerSortOrder - 1);
            }
            if (!ghost2 && p >= 0.45f)
            {
                ghost2 = true;
                SpawnBackstepAfterimage(psr, playerTr.position, mgr.PlayerSortOrder - 1);
            }

            // Tepat saat Aether menghindar mundur keluar dari depan pintu, gerbang meledak terbuka menjadi portal!
            if (!portalOpened && p >= 0.38f)
            {
                portalOpened = true;
                OpenSwirlingPortalAtGate(gateTr, gateSr, gatePos, gateSort);
            }

            yield return null;
        }

        if (!portalOpened)
            OpenSwirlingPortalAtGate(gateTr, gateSr, gatePos, gateSort);

        if (playerTr != null)
        {
            playerTr.position = safeBackPos;
            playerTr.localScale = Vector3.one;
            playerTr.localRotation = Quaternion.identity;
            SpawnBackstepDustBurst(safeBackPos, mgr.PlayerSortOrder);
        }
        if (shadowTr != null)
        {
            shadowTr.localPosition = shadowBasePos;
            shadowTr.localScale = shadowBaseScale;
        }

        mgr.SetCutsceneFacing(Vector2.up);
        mgr.SuspendProceduralVisualsForCutscene(false);
    }

    private void SpawnBackstepAfterimage(SpriteRenderer sourceSr, Vector3 worldPos, int sortOrder)
    {
        if (sourceSr == null || sourceSr.sprite == null) return;
        var ghostGo = new GameObject("VFX_EvadeAfterimage");
        ghostGo.transform.position = worldPos;
        var gsr = ghostGo.AddComponent<SpriteRenderer>();
        gsr.sprite = sourceSr.sprite;
        gsr.flipX = sourceSr.flipX;
        gsr.color = new Color(0.58f, 0.34f, 0.95f, 0.46f);
        gsr.sortingOrder = sortOrder;
        StartCoroutine(ScaleAndFadeDestroy(ghostGo, gsr, 1.0f, 0.96f, 0.24f));
    }

    private void SpawnBackstepDustBurst(Vector3 feetPos, int playerSort)
    {
        Sprite haloSpr = GetOrCreateRadialGlowSprite();
        for (int i = -1; i <= 1; i += 2)
        {
            var dustGo = new GameObject("VFX_BackstepDust");
            dustGo.transform.position = feetPos + new Vector3(i * 0.14f, 0.04f, 0f);
            var dsr = dustGo.AddComponent<SpriteRenderer>();
            dsr.sprite = haloSpr;
            dsr.color = new Color(0.75f, 0.65f, 0.88f, 0.55f);
            dsr.sortingOrder = playerSort - 1;
            StartCoroutine(ScaleAndFadeDestroy(dustGo, dsr, 0.18f, 0.55f, 0.28f));
        }
    }

    private IEnumerator AutoWalkNaturalToGate(Vector2 gatePos)
    {
        if (playerTr == null || mgr == null) yield break;

        Vector2 startPos = playerTr.position;
        Vector2 doorStandPos = new Vector2(gatePos.x, gatePos.y - 0.30f);
        Vector2 gateCamFocus = new Vector2(gatePos.x, gatePos.y - 0.12f);

        // Bangun kurva Bezier mulus menuju lorong tengah gerbang (tanpa berhenti kaku di setiap titik belok)
        List<Vector2> path = new List<Vector2>(18);
        bool almostAligned = Mathf.Abs(startPos.x - gatePos.x) <= 0.95f && startPos.y <= doorStandPos.y;
        if (almostAligned)
        {
            const int directSamples = 8;
            for (int i = 1; i <= directSamples; i++)
                path.Add(Vector2.Lerp(startPos, doorStandPos, i / (float)directSamples));
        }
        else
        {
            bool highWing = startPos.y > 3.15f && Mathf.Abs(startPos.x - gatePos.x) > 1.85f;
            float aisleJoinY = highWing
                ? 2.45f
                : Mathf.Clamp(startPos.y + 1.15f, 1.65f, gatePos.y - 1.30f);
            Vector2 ctrl = new Vector2(Mathf.Lerp(startPos.x, gatePos.x, highWing ? 0.48f : 0.62f), aisleJoinY);

            const int curveSamples = 14;
            for (int i = 1; i <= curveSamples; i++)
            {
                float u = i / (float)curveSamples;
                float omt = 1f - u;
                Vector2 pt = (omt * omt) * startPos + (2f * omt * u) * ctrl + (u * u) * doorStandPos;
                path.Add(pt);
            }
        }

        int pathIdx = 0;
        Vector2 initialDir = (path[0] - startPos);
        Vector2 steerDir = initialDir.sqrMagnitude > 0.0001f ? initialDir.normalized : Vector2.up;
        mgr.SetCutsceneFacing(steerDir);

        float elapsed = 0f;
        float stallTimer = 0f;
        Vector2 lastCheckPos = startPos;
        bool bypassCollisions = false;
        const float maxSeconds = 18.0f;

        while (elapsed < maxSeconds && playerTr != null)
        {
            Vector2 pos = playerTr.position;
            Vector2 toDoor = doorStandPos - pos;
            float distToDoor = toDoor.magnitude;
            if (distToDoor <= 0.11f)
                break;

            // Majukan titik target "lookahead" di sepanjang kurva agar belokan terasa halus & mengalir
            while (pathIdx < path.Count - 1)
            {
                float lookaheadDist = pathIdx < path.Count - 2 ? 0.85f : 0.50f;
                if (Vector2.Distance(pos, path[pathIdx]) <= lookaheadDist)
                    pathIdx++;
                else
                    break;
            }

            Vector2 carrotTarget = (pathIdx >= path.Count - 1 || distToDoor < 1.25f) ? doorStandPos : path[pathIdx];
            Vector2 toCarrot = carrotTarget - pos;
            Vector2 desiredDir = toCarrot.sqrMagnitude > 0.0001f ? toCarrot.normalized : Vector2.up;

            // Dekat ambang gerbang utama, izinkan langkah pelan naik ke atas undakan batu tanpa tersangkut collider pintu
            if (!bypassCollisions && distToDoor < 1.35f && Mathf.Abs(pos.x - gatePos.x) < 1.15f)
                bypassCollisions = true;

            if (!bypassCollisions)
            {
                desiredDir = SteerAroundCourtyardObstacles(pos, desiredDir);
                if ((pos - lastCheckPos).sqrMagnitude < 0.0003f)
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

            // Putar arah jalan secara halus (maks ~195 deg/dtk) agar perubahan arah tidak patah
            float maxStepRad = 195f * Mathf.Deg2Rad * Time.deltaTime;
            Vector3 rotated = Vector3.RotateTowards(steerDir, desiredDir, maxStepRad, 0f);
            steerDir = rotated.sqrMagnitude > 0.0001f ? ((Vector2)rotated).normalized : desiredDir;

            // Kurva kecepatan natural: mulai pelan, jelajah tenang, dan melambat lembut tepat sebelum berhenti di pintu
            float startEase = Mathf.SmoothStep(0.32f, 1.0f, Mathf.Clamp01(elapsed / 0.45f));
            float arriveEase = Mathf.Lerp(0.46f, 1.0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distToDoor / 0.95f)));
            float speedMul = Mathf.Clamp(0.44f * startEase * arriveEase, 0.20f, 0.44f);

            // Kamera perlahan bergeser dari mengikuti Aether menuju bingkai penuh gerbang
            float camBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - (distToDoor / 4.8f)));
            Vector2 camTarget = Vector2.Lerp(pos + new Vector2(0f, 0.42f), gateCamFocus, camBlend);
            float camZoom = Mathf.Lerp(5.15f, 4.65f, camBlend);
            mgr.SetCutsceneCamera(camTarget, camZoom);

            mgr.SetCutsceneMove(steerDir, speedMul, bypassCollisions);
            elapsed += Time.deltaTime;
            yield return null;
        }

        mgr.SetCutsceneCamera(gateCamFocus, 4.65f);
        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        yield return new WaitForSeconds(0.16f);
        mgr.SetCutsceneFacing(Vector2.up);
    }

    private IEnumerator AutoWalkAetherTo(Vector2 target, float speedMul, bool ignoreCollisions, float maxSeconds, bool easeSpeed = false)
    {
        if (playerTr == null || mgr == null) yield break;

        float elapsed = 0f;
        float stallTimer = 0f;
        Vector2 startPos = playerTr.position;
        Vector2 lastCheckPos = startPos;
        Vector2 initDir = target - startPos;
        Vector2 steerDir = initDir.sqrMagnitude > 0.0001f ? initDir.normalized : Vector2.up;
        bool bypassCollisions = ignoreCollisions;

        while (elapsed < maxSeconds && playerTr != null)
        {
            Vector2 pos = playerTr.position;
            Vector2 toTarget = target - pos;
            float dist = toTarget.magnitude;
            if (dist <= 0.12f)
                break;

            Vector2 desiredDir = toTarget / dist;
            if (!bypassCollisions)
            {
                desiredDir = SteerAroundCourtyardObstacles(pos, desiredDir);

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

            float maxStepRad = 210f * Mathf.Deg2Rad * Time.deltaTime;
            Vector3 rotated = Vector3.RotateTowards(steerDir, desiredDir, maxStepRad, 0f);
            steerDir = rotated.sqrMagnitude > 0.0001f ? ((Vector2)rotated).normalized : desiredDir;

            float activeSpeed = speedMul;
            if (easeSpeed)
            {
                float startEase = Mathf.SmoothStep(0.38f, 1.0f, Mathf.Clamp01(elapsed / 0.38f));
                float arriveEase = Mathf.Lerp(0.78f, 1.0f, Mathf.Clamp01(dist / 0.55f));
                activeSpeed = speedMul * startEase * arriveEase;
            }

            mgr.SetCutsceneMove(steerDir, activeSpeed, bypassCollisions);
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
        // Pendaran ungu lembut di titik sentuh lingkaran sihir (di belakang karakter, tanpa ledakan)
        Sprite glowSpr = GetOrCreateRadialGlowSprite();
        var touchFlashGo = new GameObject("VFX_GateTouchGlow");
        touchFlashGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
        touchFlashGo.transform.localScale = Vector3.one * 0.25f;
        var tfsr = touchFlashGo.AddComponent<SpriteRenderer>();
        tfsr.sprite = glowSpr;
        tfsr.color = new Color(0.90f, 0.55f, 1f, 0.58f);
        tfsr.sortingOrder = gateSort + 5;
        StartCoroutine(ScaleAndFadeDestroy(touchFlashGo, tfsr, 0.25f, 1.05f, 0.50f));

        // Cincin sihir berdenyut ungu halus di pintu (berada di permukaan gerbang, di belakang Aether)
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var ringGo = new GameObject("VFX_GateRunePulse");
            ringGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
            ringGo.transform.localScale = Vector3.one * 0.14f;
            var rsr = ringGo.AddComponent<SpriteRenderer>();
            rsr.sprite = runicSpr;
            rsr.color = new Color(0.92f, 0.48f, 1f, 0.78f);
            rsr.sortingOrder = gateSort + 4;
            StartCoroutine(ScaleAndFadeDestroy(ringGo, rsr, 0.14f, 0.56f, 0.65f));
        }

        if (gateSr != null)
            StartCoroutine(FlashRendererPurple(gateSr, 0.65f));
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

    private IEnumerator RunMagicCircleOpeningRitualRoutine(
        Vector2 gatePos,
        Vector2 runeCenter,
        SpriteRenderer gateSr,
        int gateSort,
        List<Transform> cornerFires,
        Transform gargoyleLTr,
        Transform gargoyleRTr)
    {
        UpdateObjectiveText("Aether menyentuh segel gerbang...");
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        Sprite haloSpr  = GetOrCreateRadialGlowSprite();
        Sprite wt0 = Resources.Load<Sprite>("Stage1/Cutscene/aether_walltouch_0");
        Sprite wt1 = Resources.Load<Sprite>("Stage1/Cutscene/aether_walltouch_1");
        Sprite wt2 = Resources.Load<Sprite>("Stage1/Cutscene/aether_walltouch_2");

        // Nonaktifkan stride juice otomatis sementara agar animasi menyentuh tembok & napas tubuh mulus
        // Pastikan sortingOrder karakter selalu berada di depan tembok/gerbang & efek magic circle agar tidak pernah hilang/tenggelam
        mgr.SuspendProceduralVisualsForCutscene(true);
        YSortSprite playerYs = playerTr.GetComponent<YSortSprite>();
        if (playerYs != null) playerYs.Configure(0f, 10, true);

        Animator pAnim = playerTr.GetComponent<Animator>();
        SpriteRenderer pSr = mgr.playerSpriteRenderer ?? playerTr.GetComponent<SpriteRenderer>();

        Vector3 standBasePos = playerTr.position;
        Vector3 reachStartPos = standBasePos;
        Vector3 forwardPressPos = new Vector3(gatePos.x, gatePos.y - 0.22f, standBasePos.z);
        bool stepCompleted = false;

        // Kilau lembut di posisi telapak tangan kiri pada sprite 2-tangan (x = -0.41f, y = +1.34f dari pivot Aether)
        Vector3 palmLocalOffset = new Vector3(-0.41f, 1.34f, 0f);
        var palmGlowGo = new GameObject("PalmContactAura");
        palmGlowGo.transform.position = playerTr.position + palmLocalOffset;
        palmGlowGo.transform.localScale = Vector3.zero;
        var palmGlowSr = palmGlowGo.AddComponent<SpriteRenderer>();
        palmGlowSr.sprite = haloSpr;
        palmGlowSr.color = new Color(0.92f, 0.56f, 1f, 0f);
        palmGlowSr.sortingOrder = gateSort + 6;

        GameObject palmRingGo = null;
        SpriteRenderer palmRingSr = null;
        if (runicSpr != null)
        {
            palmRingGo = new GameObject("PalmTouchSealRing");
            palmRingGo.transform.position = playerTr.position + palmLocalOffset;
            palmRingGo.transform.localScale = Vector3.zero;
            palmRingSr = palmRingGo.AddComponent<SpriteRenderer>();
            palmRingSr.sprite = runicSpr;
            palmRingSr.color = new Color(1f, 0.75f, 1f, 0f);
            palmRingSr.sortingOrder = gateSort + 7;
        }

        // Dua lapis Magic Circle pada pintu (strictly di atas pintu & di belakang Aether agar karakter tetap terlihat utuh)
        GameObject outerRuneGo = null, innerRuneGo = null, floorRuneGo = null, coreGlowGo = null;
        SpriteRenderer outerRuneSr = null, innerRuneSr = null, floorRuneSr = null, coreGlowSr = null;

        if (runicSpr != null)
        {
            outerRuneGo = new GameObject("RitualGate_OuterRune");
            outerRuneGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
            outerRuneSr = outerRuneGo.AddComponent<SpriteRenderer>();
            outerRuneSr.sprite = runicSpr;
            outerRuneSr.color = new Color(0.88f, 0.42f, 1f, 0f);
            outerRuneSr.sortingOrder = gateSort + 3;

            innerRuneGo = new GameObject("RitualGate_InnerRune");
            innerRuneGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
            innerRuneSr = innerRuneGo.AddComponent<SpriteRenderer>();
            innerRuneSr.sprite = runicSpr;
            innerRuneSr.color = new Color(1f, 0.78f, 1f, 0f);
            innerRuneSr.sortingOrder = gateSort + 4;

            floorRuneGo = new GameObject("RitualGate_FloorSeal");
            floorRuneGo.transform.position = new Vector3(gatePos.x, gatePos.y + 0.14f, 0f);
            floorRuneSr = floorRuneGo.AddComponent<SpriteRenderer>();
            floorRuneSr.sprite = runicSpr;
            floorRuneSr.color = new Color(0.82f, 0.35f, 1f, 0f);
            floorRuneSr.sortingOrder = gateSort + 1;
        }

        coreGlowGo = new GameObject("RitualGate_CoreGlow");
        coreGlowGo.transform.position = new Vector3(runeCenter.x, runeCenter.y, 0f);
        coreGlowSr = coreGlowGo.AddComponent<SpriteRenderer>();
        coreGlowSr.sprite = haloSpr;
        coreGlowSr.color = new Color(0.88f, 0.45f, 1f, 0f);
        coreGlowSr.sortingOrder = gateSort + 2;

        Color gateBaseColor = gateSr != null ? gateSr.color : Color.white;
        bool wallTouched = false;
        bool ignitedFires = false;
        bool ignitedEyes = false;
        bool climaxChime = false;
        float sparkTimer = 0f;
        float rippleTimer = 0f;

        const float touchMoment = 0.42f;
        const float withdrawStart = 3.70f;
        const float lowerEnd = 3.86f;
        const float ritualDuration = 4.0f;
        float elapsed = 0f;

        // Langkah pendek awal mendekap gerbang sebelum mengangkat tangan menyentuh tembok
        mgr.SetCutsceneMove(Vector2.up, 0.20f, true);

        while (elapsed < ritualDuration)
        {
            elapsed += Time.deltaTime;
            float p = Mathf.Clamp01(elapsed / ritualDuration);

            // Fase langkah masuk singkat (0 -> 0.22s) lalu ganti ke sprite 2-tangan mengangkat lengan kiri
            if (!stepCompleted && elapsed >= 0.22f)
            {
                stepCompleted = true;
                mgr.SetCutsceneMove(Vector2.zero, 0f, true);
                mgr.SetCutsceneFacing(Vector2.up);
                reachStartPos = playerTr.position;
                forwardPressPos = new Vector3(gatePos.x, Mathf.Clamp(reachStartPos.y + 0.05f, gatePos.y - 0.30f, gatePos.y - 0.20f), standBasePos.z);
                if (pAnim != null && wt0 != null) pAnim.enabled = false;
            }

            // Gerakan tubuh & pergantian sprite 2-tangan asli (mengangkat tangan -> menyentuh tembok -> bernapas -> menurunkan tangan)
            if (elapsed < touchMoment)
            {
                float reachU = Mathf.SmoothStep(0f, 1f, elapsed / touchMoment);
                if (stepCompleted)
                {
                    float pressU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - 0.22f) / (touchMoment - 0.22f)));
                    playerTr.position = Vector3.Lerp(reachStartPos, forwardPressPos, pressU);
                    if (pSr != null && wt0 != null) pSr.sprite = wt0;
                }

                playerTr.localScale = new Vector3(Mathf.Lerp(1f, 0.98f, reachU), Mathf.Lerp(1f, 1.028f, reachU), 1f);
                playerTr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 2.0f, reachU));
            }
            else if (elapsed < withdrawStart)
            {
                float holdTime = elapsed - touchMoment;
                float recoilFade = Mathf.Clamp01(holdTime / 0.20f);
                float impactRecoil = Mathf.Sin(recoilFade * Mathf.PI) * 1.1f;
                float breath = Mathf.Sin(holdTime * 3.2f);
                float arcaneTremor = p > 0.55f ? Mathf.Sin(elapsed * 20f) * Mathf.InverseLerp(0.55f, 1f, p) * 0.006f : 0f;

                if (pSr != null)
                {
                    if (holdTime < 0.14f && wt1 != null) pSr.sprite = wt1;
                    else if (breath > 0.10f && wt2 != null) pSr.sprite = wt2;
                    else if (wt1 != null) pSr.sprite = wt1;
                }

                playerTr.position = forwardPressPos + new Vector3(arcaneTremor * 0.4f, 0.010f * breath, 0f);
                playerTr.localScale = new Vector3(1f - 0.015f * breath, 1.01f + 0.020f * breath, 1f);
                playerTr.localRotation = Quaternion.Euler(0f, 0f, 1.8f + 0.90f * breath + impactRecoil);
            }
            else
            {
                float retU = Mathf.SmoothStep(0f, 1f, (elapsed - withdrawStart) / (ritualDuration - withdrawStart));
                if (elapsed < lowerEnd)
                {
                    if (pSr != null && wt0 != null) pSr.sprite = wt0;
                }
                else
                {
                    if (pAnim != null && !pAnim.enabled)
                    {
                        pAnim.enabled = true;
                        mgr.SetCutsceneFacing(Vector2.up);
                    }
                }

                playerTr.position = Vector3.Lerp(forwardPressPos, standBasePos, retU);
                playerTr.localScale = Vector3.Lerp(playerTr.localScale, Vector3.one, Time.deltaTime * 12f);
                playerTr.localRotation = Quaternion.Slerp(playerTr.localRotation, Quaternion.identity, Time.deltaTime * 12f);
            }

            // Momen jari/telapak tangan tepat menyentuh tembok & lingkaran sihir!
            Vector3 palmPos = playerTr.position + palmLocalOffset;
            if (!wallTouched && elapsed >= touchMoment)
            {
                wallTouched = true;
                UpdateObjectiveText("Lingkaran Sihir tersentuh — menyalurkan energi pembuka segel...");
                PlayCutsceneSound("Audio/star_1", 0.92f);
                PlayCutsceneSound("PlayerAudio/skill_3_sihir_void", 0.78f);
                SpawnTouchAndDoorPurpleFlash(gateSr, palmPos, gateSort);
                SpawnTouchAndDoorPurpleFlash(gateSr, runeCenter, gateSort);
            }

            // Posisi & denyut cahaya lembut di telapak tangan selama menempel ke pintu/tembok
            palmGlowGo.transform.position = palmPos;
            if (palmRingGo != null) palmRingGo.transform.position = palmPos;

            float contactWeight = elapsed < touchMoment
                ? 0f
                : (elapsed < withdrawStart ? 1f : 1f - Mathf.Clamp01((elapsed - withdrawStart) / (ritualDuration - withdrawStart)));

            if (contactWeight > 0.01f)
            {
                float palmPulse = 0.88f + 0.14f * Mathf.Sin(elapsed * 10f);
                float gScale = Mathf.Lerp(0.24f, 0.44f, p) * palmPulse * contactWeight;
                palmGlowGo.transform.localScale = new Vector3(gScale, gScale, 1f);
                palmGlowSr.color = new Color(0.95f, 0.62f, 1f, 0.62f * contactWeight);

                if (palmRingGo != null)
                {
                    palmRingGo.transform.Rotate(0f, 0f, -180f * Time.deltaTime);
                    float prScale = 0.10f * palmPulse * contactWeight;
                    palmRingGo.transform.localScale = new Vector3(prScale, prScale, 1f);
                    palmRingSr.color = new Color(1f, 0.76f, 1f, 0.78f * contactWeight);
                }

                rippleTimer += Time.deltaTime;
                if (rippleTimer >= 0.90f && elapsed < withdrawStart - 0.25f)
                {
                    rippleTimer = 0f;
                    var rippleGo = new GameObject("PalmContactRipple");
                    rippleGo.transform.position = palmPos;
                    var rsr = rippleGo.AddComponent<SpriteRenderer>();
                    rsr.sprite = runicSpr != null ? runicSpr : haloSpr;
                    rsr.color = new Color(0.94f, 0.56f, 1f, 0.65f);
                    rsr.sortingOrder = gateSort + 6;
                    float fromS = runicSpr != null ? 0.07f : 0.22f;
                    float toS = runicSpr != null ? 0.24f : 0.65f;
                    StartCoroutine(ScaleAndFadeDestroy(rippleGo, rsr, fromS, toS, 0.55f));
                }
            }

            // Putaran Magic Circle gerbang semakin cepat selama 4 detik menuju terbukanya portal
            float chargeRatio = wallTouched ? Mathf.Clamp01((elapsed - touchMoment) / (ritualDuration - touchMoment)) : 0f;
            float chargeEase = chargeRatio * chargeRatio;
            float spinSpeed = Mathf.Lerp(45f, 380f, chargeEase);

            if (outerRuneGo != null)
            {
                outerRuneGo.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
                float os = Mathf.Lerp(0.12f, 0.44f, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, chargeRatio * 1.25f))) * (1f + 0.04f * Mathf.Sin(elapsed * 8f));
                outerRuneGo.transform.localScale = new Vector3(os, os, 1f);
                outerRuneSr.color = new Color(0.92f, 0.48f, 1f, wallTouched ? Mathf.Clamp01(0.35f + chargeRatio * 1.2f) : 0f);
            }
            if (innerRuneGo != null)
            {
                innerRuneGo.transform.Rotate(0f, 0f, -spinSpeed * 1.25f * Time.deltaTime);
                float ins = Mathf.Lerp(0.08f, 0.26f, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, chargeRatio * 1.3f)));
                innerRuneGo.transform.localScale = new Vector3(ins, ins, 1f);
                innerRuneSr.color = new Color(1f, 0.82f, 1f, wallTouched ? Mathf.Clamp01(0.30f + chargeRatio * 1.2f) : 0f);
            }
            if (floorRuneGo != null)
            {
                floorRuneGo.transform.Rotate(0f, 0f, (spinSpeed * 0.45f) * Time.deltaTime);
                float fs = Mathf.Lerp(0.16f, 0.42f, chargeRatio);
                floorRuneGo.transform.localScale = new Vector3(fs, fs * 0.82f, 1f);
                floorRuneSr.color = new Color(0.85f, 0.40f, 1f, wallTouched ? Mathf.Clamp01(0.28f + chargeRatio * 1.0f) * 0.80f : 0f);
            }
            if (coreGlowGo != null)
            {
                float gs = Mathf.Lerp(0.38f, 1.35f, chargeEase);
                coreGlowGo.transform.localScale = new Vector3(gs, gs, 1f);
                coreGlowSr.color = wallTouched
                    ? Color.Lerp(new Color(0.78f, 0.30f, 1f, 0.25f), new Color(0.95f, 0.72f, 1f, 0.52f), chargeEase)
                    : new Color(0.78f, 0.30f, 1f, 0f);
            }
            if (gateSr != null && wallTouched)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 7f);
                gateSr.color = Color.Lerp(gateBaseColor, new Color(1.45f, 1.15f, 1.75f, 1f), Mathf.Clamp01(chargeRatio * 0.75f + pulse * 0.15f));
            }

            // Aliran partikel ungu dari sekitar gerbang terserap masuk ke Magic Circle
            sparkTimer += Time.deltaTime;
            if (wallTouched && sparkTimer >= 0.14f)
            {
                sparkTimer = 0f;
                var mote = new GameObject("RitualChargeSpark");
                var msr = mote.AddComponent<SpriteRenderer>();
                msr.sprite = haloSpr;
                msr.color = new Color(0.92f, 0.64f, 1f, 0.78f);
                msr.sortingOrder = gateSort + 5;
                StartCoroutine(SwirlMoteInward(mote.transform, msr, runeCenter, UnityEngine.Random.Range(0f, Mathf.PI * 2f)));
            }

            // Detik 1.35: Seluruh api brazier & obor yang ada di sudut menyala ungu (1:1 sesuai jumlah api)
            if (!ignitedFires && elapsed >= 1.35f)
            {
                ignitedFires = true;
                UpdateObjectiveText("Api pada setiap sudut menyala membara!");
                PlayCutsceneSound("Audio/star_2", 0.92f);
                List<SpriteRenderer> flareRenderers = IgniteCornerFires(cornerFires);
                StartCoroutine(AnimateCornerFlamesLoop(flareRenderers));
            }

            // Detik 2.55: Mata kedua Patung Iblis menyala merah!
            if (!ignitedEyes && elapsed >= 2.55f)
            {
                ignitedEyes = true;
                UpdateObjectiveText("Mata Patung Iblis menyala — Portal segera terbuka!");
                PlayCutsceneSound("PlayerAudio/skill_4_serangan_energi", 0.75f);
                List<Transform> demonEyes = IgniteGargoyleRedEyes(gargoyleLTr, gargoyleRTr);
                StartCoroutine(AnimateDemonRedEyesLoop(demonEyes));
                mgr.ShowSkillBanner("PENJAGA GERBANG BANGKIT!");
            }

            // Detik 3.65: Segel portal selaras sempurna dan siap terbuka mulus
            if (!climaxChime && elapsed >= 3.65f)
            {
                climaxChime = true;
                PlayCutsceneSound("Audio/skill_ultimate_pop", 0.72f);
            }

            yield return null;
        }

        if (pAnim != null && !pAnim.enabled) pAnim.enabled = true;
        mgr.SetCutsceneMove(Vector2.zero, 0f, true);
        mgr.SetCutsceneFacing(Vector2.up);
        playerTr.position = standBasePos;
        playerTr.localScale = Vector3.one;
        playerTr.localRotation = Quaternion.identity;
        mgr.SuspendProceduralVisualsForCutscene(false);

        if (palmGlowGo != null) Destroy(palmGlowGo);
        if (palmRingGo != null) Destroy(palmRingGo);
        if (gateSr != null) gateSr.color = gateBaseColor;
        if (outerRuneGo != null) Destroy(outerRuneGo);
        if (innerRuneGo != null) Destroy(innerRuneGo);
        if (floorRuneGo != null) Destroy(floorRuneGo);
        if (coreGlowGo != null) Destroy(coreGlowGo);
    }

    private List<SpriteRenderer> IgniteCornerFires(List<Transform> cornerFires)
    {
        var list = new List<SpriteRenderer>();
        Sprite haloSpr = GetOrCreateRadialGlowSprite();
        int playerOrder = mgr != null ? mgr.PlayerSortOrder : 0;

        // Sesuaikan 1:1 tepat di posisi nyala api tiap A6_Brazier & A6_Torch (tanpa api palsu di tembok kosong)
        foreach (Transform prop in cornerFires)
        {
            if (prop == null) continue;
            var propSr = prop.GetComponent<SpriteRenderer>();
            int baseOrder = propSr != null ? propSr.sortingOrder : 0;
            bool isTorch = prop.name.Contains("_Torch_");

            // brazier_1/2: 72x109 @40PPU pivY=0.08 -> puncak api di localY ~ 1.58f
            // wall_torch : 20x36  @40PPU pivY=0.10 -> puncak api di localY ~ 0.50f
            Vector3 flameLocal = isTorch ? new Vector3(0f, 0.50f, 0f) : new Vector3(0f, 1.58f, 0f);
            float haloTargetScale = isTorch ? 0.44f : 0.92f;

            var flameGo = new GameObject("RitualCornerFire");
            flameGo.transform.SetParent(prop, false);
            flameGo.transform.localPosition = flameLocal;
            flameGo.transform.localScale = Vector3.zero;
            var fsr = flameGo.AddComponent<SpriteRenderer>();
            fsr.sprite = haloSpr;
            fsr.color = new Color(0.78f, 0.28f, 1.0f, 0.84f);
            fsr.sortingOrder = Mathf.Max(baseOrder + 6, playerOrder + 6);

            var coreGo = new GameObject("Core");
            coreGo.transform.SetParent(flameGo.transform, false);
            coreGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            coreGo.transform.localScale = Vector3.one * 0.44f;
            var csr = coreGo.AddComponent<SpriteRenderer>();
            csr.sprite = haloSpr;
            csr.color = new Color(0.98f, 0.72f, 1.0f, 0.94f);
            csr.sortingOrder = fsr.sortingOrder + 1;

            StartCoroutine(ScaleTransformRoutine(flameGo.transform, 0.05f, haloTargetScale, 0.28f));
            list.Add(fsr);
            list.Add(csr);
        }

        return list;
    }

    private IEnumerator AnimateCornerFlamesLoop(List<SpriteRenderer> flames)
    {
        float phase = 0f;
        float emberTimer = 0f;
        Sprite haloSpr = GetOrCreateRadialGlowSprite();

        while (keepPortalFXAlive)
        {
            phase += Time.deltaTime;
            emberTimer += Time.deltaTime;
            bool spawnEmber = emberTimer >= 0.22f;
            if (spawnEmber) emberTimer = 0f;

            for (int i = 0; i < flames.Count; i++)
            {
                var sr = flames[i];
                if (sr == null) continue;
                float f = 0.88f + 0.18f * Mathf.Sin(phase * 11f + i * 1.1f);
                Color c = sr.color;
                c.a = Mathf.Clamp(0.72f + 0.24f * Mathf.Cos(phase * 9f + i * 0.7f), 0.62f, 0.96f);
                sr.color = c;
                if (sr.gameObject.name == "Core")
                {
                    sr.transform.localScale = new Vector3(0.44f * f, 0.50f * f, 1f);
                    if (spawnEmber && i % 4 == ((int)(phase * 7f)) % 4)
                    {
                        var emberGo = new GameObject("FlameEmber");
                        emberGo.transform.position = sr.transform.position + new Vector3(UnityEngine.Random.Range(-0.10f, 0.10f), 0.06f, 0f);
                        var esr = emberGo.AddComponent<SpriteRenderer>();
                        esr.sprite = haloSpr;
                        esr.color = new Color(0.90f, 0.52f, 1f, 0.90f);
                        esr.sortingOrder = sr.sortingOrder + 1;
                        StartCoroutine(RiseAndFadeEmber(emberGo.transform, esr));
                    }
                }
            }
            yield return null;
        }
    }

    private IEnumerator RiseAndFadeEmber(Transform tr, SpriteRenderer sr)
    {
        float dur = 0.60f;
        float t = 0f;
        Vector3 start = tr.position;
        float driftX = UnityEngine.Random.Range(-0.14f, 0.14f);
        while (t < dur && tr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            tr.position = start + new Vector3(driftX * p, p * 0.55f, 0f);
            float s = Mathf.Lerp(0.14f, 0.02f, p);
            tr.localScale = new Vector3(s, s, 1f);
            if (sr != null)
            {
                Color c = sr.color;
                c.a = (1f - p) * 0.90f;
                sr.color = c;
            }
            yield return null;
        }
        if (tr != null) Destroy(tr.gameObject);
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

        float dur = 0.85f;
        float t = 0f;
        while (t < dur && playerTr != null)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / dur);
            float ease = Mathf.SmoothStep(0f, 1f, p);

            playerTr.position = Vector3.Lerp(startPos, endPos, ease);
            playerTr.localRotation = Quaternion.Euler(0f, 0f, ease * 65f);
            float sc = Mathf.Lerp(1f, 0.14f, ease * ease);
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

        PlayCutsceneSound("Audio/star_all", 0.92f);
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
        rt.sizeDelta = new Vector2(560f, 285f);
        gameCompletedRoot.GetComponent<Image>().color = new Color(0.07f, 0.04f, 0.15f, 0.95f);
        var outl = gameCompletedRoot.AddComponent<Outline>();
        outl.effectColor = new Color(0.88f, 0.48f, 1f, 1f);
        outl.effectDistance = new Vector2(2f, -2f);

        var tGo = new GameObject("Txt_GameCompletedTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGo.transform.SetParent(gameCompletedRoot.transform, false);
        var trt = tGo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.62f); trt.anchorMax = new Vector2(1f, 0.92f);
        trt.offsetMin = new Vector2(20f, 0f); trt.offsetMax = new Vector2(-20f, 0f);
        var tmp = tGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "CHAPTER 1 SELESAI!\nGEMA BARA TERAKHIR MENYALA";
        tmp.fontSize = 23f;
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

        CreateEndingButton(gameCompletedRoot.transform, "ULANGI STAGE 1", new Vector2(-175f, -72f),
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        CreateEndingButton(gameCompletedRoot.transform, "FLASHBACK KECIL", new Vector2(0f, -72f),
            () => {
                PlayerPrefs.SetString("SelectedCharacterName", "Aether");
                PlayerPrefs.SetString("TargetSceneName", "Stage1_Prologue");
                PlayerPrefs.Save();
                SceneManager.LoadScene("StoryScene");
            });
        CreateEndingButton(gameCompletedRoot.transform, "MAIN MENU", new Vector2(175f, -72f),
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
