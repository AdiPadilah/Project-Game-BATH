using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ChildhoodFlashbackController — Prolog Aether Kecil di Kerajaan Asteria dengan
/// 2 area terpisah yang jelas:
///   1. HALAMAN ISTANA (Luar): Parit & jembatan masuk, kereta kerajaan, taman pagar ungu,
///      lapangan latihan pedang, alun-alun air mancur & patung, serta fasad gerbang kastil.
///   2. DALAM ISTANA (Aula Agung & Ruang Tahta): Lantai marmer & karpet merah-ungu, kaca patri,
///      tirai kerajaan, lampu gantung kristal, meja perjamuan, mimbar buku, penjaga zirah,
///      tangga agung, dan Ruang Tahta tempat klimaks malam kehancuran terjadi.
/// </summary>
public class ChildhoodFlashbackController : MonoBehaviour
{
    private Camera mainCam;
    private Transform playerTr;
    private SpriteRenderer playerSr;
    private Transform eloraTr;
    private SpriteRenderer eloraSr;
    private GameObject eloraPromptMarker;
    private GameObject gateBeaconMarker;

    private GameObject courtyardRoot;
    private GameObject interiorRoot;
    private SpriteRenderer exteriorSkyTintSr;
    private SpriteRenderer interiorBackdropSr;

    private Sprite sprAetherFront, sprAetherSide, sprAetherBack;
    private Sprite sprEloraFront, sprEloraSide, sprEloraBack;
    private Sprite radialGlowSprite;

    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private AudioClip bgmPalace;
    private AudioClip bgmDarkCollapse;

    private Canvas hudCanvas;
    private TMP_Text txtZoneBadge;
    private TMP_Text txtObjective;
    private TMP_Text txtHint;
    private Image fadeOverlay;
    private GameObject titleCardRoot;
    private TMP_Text txtTitleMain;
    private TMP_Text txtTitleSub;

    private GameObject riftVortexRoot;
    private readonly List<Transform> riftSpins = new List<Transform>();
    private readonly List<Transform> moteTransforms = new List<Transform>();
    private readonly List<Vector3> moteBasePos = new List<Vector3>();
    private readonly List<SpriteRenderer> pulseGlows = new List<SpriteRenderer>();

    // Story & Zone State
    // 0 = Garden/Training Yard in Courtyard, 1 = Fountain Plaza in Courtyard,
    // 2 = Walk into Castle Keep Gate -> Enter Interior, 3 = Throne Room Collapse inside Palace, 4 = Done
    private int storyStep = 0;
    private bool isInsidePalace = false;
    private bool isCutscene = false;
    private Vector2 lastFacing = Vector2.down;
    private float walkAnimPhase = 0f;
    private const float MoveSpeed = 4.35f;

    // Exterior Courtyard Bounds & Landmarks
    private const float OutMinX = -13.6f;
    private const float OutMaxX =  11.2f;
    private const float OutMinY = -3.35f;
    private const float OutMaxY =  1.55f;
    private readonly Vector2 castleKeepDoorPos = new Vector2(0.0f, 1.48f);

    // Interior Palace Bounds & Landmarks
    private const float InMinX = -11.1f;
    private const float InMaxX =  11.1f;
    private const float InMinY = -3.35f;
    private const float InMaxY =  1.25f;
    private readonly Vector2 interiorSouthDoorPos = new Vector2(0.0f, -3.22f);

    private readonly Vector2 spotGardenTraining = new Vector2(-4.8f, -1.35f);
    private readonly Vector2 spotFountainPlaza  = new Vector2( 5.6f, -1.70f);
    private readonly Vector2 spotThroneRoom     = new Vector2( 0.0f,  0.10f);

    private void Start()
    {
        Time.timeScale = 1f;
        SetupCamera();
        LoadCharacterSprites();
        BuildExteriorCourtyard();
        BuildInteriorPalace();
        BuildYoungAether();
        BuildYoungElora();
        BuildHUD();
        SetupAudio();

        SetZoneActive(inside: false, instant: true);
        StartCoroutine(OpeningSequenceRoutine());
    }

    private void SetupCamera()
    {
        mainCam = Camera.main;
        if (mainCam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            mainCam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        mainCam.orthographic = true;
        mainCam.orthographicSize = 5.4f;
        mainCam.backgroundColor = new Color(0.09f, 0.06f, 0.18f, 1f);
        mainCam.transform.position = new Vector3(-8.5f, 0.0f, -10f);
    }

    private void LoadCharacterSprites()
    {
        sprAetherFront = Resources.Load<Sprite>("Story/Childhood/Chars/aether_kid_front");
        sprAetherSide  = Resources.Load<Sprite>("Story/Childhood/Chars/aether_kid_side");
        sprAetherBack  = Resources.Load<Sprite>("Story/Childhood/Chars/aether_kid_back");

        sprEloraFront  = Resources.Load<Sprite>("Story/Childhood/Chars/elora_kid_front");
        sprEloraSide   = Resources.Load<Sprite>("Story/Childhood/Chars/elora_kid_side");
        sprEloraBack   = Resources.Load<Sprite>("Story/Childhood/Chars/elora_kid_back");
    }

    private void SetupAudio()
    {
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.volume = 0.42f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        bgmPalace = Resources.Load<AudioClip>("Audio/bgm_childhood_palace");
        bgmDarkCollapse = Resources.Load<AudioClip>("PlayerAudio/bgm_dark_ambient_loop");

        if (bgmPalace != null)
        {
            bgmSource.clip = bgmPalace;
            bgmSource.Play();
        }
    }

    // =========================================================================
    // 1. HALAMAN ISTANA (OUTDOOR COURTYARD)
    // =========================================================================
    private void BuildExteriorCourtyard()
    {
        courtyardRoot = new GameObject("Area1_HalamanIstana");
        Transform root = courtyardRoot.transform;

        // Langit luar malam-senja kerajaan
        var skyGo = new GameObject("ExteriorSky");
        skyGo.transform.SetParent(root, false);
        skyGo.transform.position = new Vector3(0f, 1.5f, 5f);
        skyGo.transform.localScale = new Vector3(54f, 28f, 1f);
        exteriorSkyTintSr = skyGo.AddComponent<SpriteRenderer>();
        exteriorSkyTintSr.sprite = CreateSolidSprite();
        exteriorSkyTintSr.color = new Color(0.11f, 0.08f, 0.22f, 1f);
        exteriorSkyTintSr.sortingOrder = -500;

        // Ubin Halaman Luar (Cobblestone & Crest Plaza)
        Sprite tileCobble = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_path");
        Sprite tileCross  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crossroad");
        Sprite tileCrest  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_ornate");

        const float stepX = 2.04f;
        const float stepY = 1.68f;
        for (int ix = -7; ix <= 6; ix++)
        {
            float gx = ix * stepX;
            for (int iy = -2; iy <= 1; iy++)
            {
                float gy = iy * stepY - 0.15f;
                Sprite spr = tileCobble;
                if (ix == 0 && iy == -1 && tileCross != null) spr = tileCross;
                else if (ix == 3 && iy == 0 && tileCrest != null) spr = tileCrest;
                else if (ix == -2 && iy == -1 && tileCross != null) spr = tileCross;
                if (spr == null) continue;

                var tGo = new GameObject("ExtFloorTile");
                tGo.transform.SetParent(root, false);
                tGo.transform.position = new Vector3(gx, gy, 0f);
                tGo.transform.localScale = new Vector3(2.15f, 2.15f, 1f);
                var tsr = tGo.AddComponent<SpriteRenderer>();
                tsr.sprite = spr;
                tsr.sortingOrder = -420;
            }
        }

        // Jalur Karpet Kerajaan Luar: dari Jembatan Barat -> Tengah -> Masuk Gerbang Kastil
        Sprite runner = Resources.Load<Sprite>("Story/Childhood/Env/carpet_runner_purple");
        Sprite carpetBlock = Resources.Load<Sprite>("Story/Childhood/Env/carpet_purple");
        if (runner != null)
        {
            for (float cx = -11.5f; cx <= 6.5f; cx += 2.25f)
            {
                var cGo = new GameObject("CourtyardPathRunner");
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(cx, -1.65f, 0f);
                cGo.transform.localScale = new Vector3(2.35f, 2.35f, 1f);
                cGo.AddComponent<SpriteRenderer>().sprite = runner;
                cGo.GetComponent<SpriteRenderer>().sortingOrder = -360;
            }
        }
        if (carpetBlock != null)
        {
            for (float cy = -0.8f; cy <= 0.9f; cy += 1.45f)
            {
                var cGo = new GameObject("KeepGateEntryCarpet");
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(0.0f, cy, 0f);
                cGo.transform.localScale = new Vector3(2.1f, 2.0f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpetBlock;
                csr.sortingOrder = -355;
            }
        }

        // Parit Air & Jembatan Gerbang Barat
        SpawnEnvProp(root, "Moat_N", "Story/Childhood/Env/water_moat", new Vector2(-15.5f, 0.70f), 2.35f, -430, false);
        SpawnEnvProp(root, "Moat_S", "Story/Childhood/Env/water_moat", new Vector2(-15.5f, -3.00f), 2.35f, -430, false);
        SpawnEnvProp(root, "West_Drawbridge", "Story/Childhood/Env/drawbridge", new Vector2(-14.6f, -1.55f), 2.15f, -350, false);
        SpawnEnvProp(root, "West_Bridge", "Story/Childhood/Env/bridge_stone", new Vector2(-14.8f, 1.35f), 1.95f, -350, false);

        // Fasad Luar Istana di Utara (Gerbang Utama Kastil tepat di X=0 + Dinding Gargoyle & Menara!)
        SpawnEnvProp(root, "Castle_MainKeepGate", "Story/Childhood/Env/castle_keep_gate", new Vector2(0.0f, 2.75f), 2.65f, -250, false);
        SpawnEnvProp(root, "Tower_KeepL", "Story/Childhood/Env/tower_purple_2", new Vector2(-3.2f, 3.05f), 2.38f, -245, false);
        SpawnEnvProp(root, "Tower_KeepR", "Story/Childhood/Env/tower_purple_1", new Vector2( 3.2f, 3.05f), 2.40f, -245, false);
        SpawnEnvProp(root, "Wall_Gargoyle_W", "Story/Childhood/Env/fortress_wall_gargoyle", new Vector2(-7.8f, 2.60f), 2.35f, -260, false);
        SpawnEnvProp(root, "Wall_Gargoyle_E", "Story/Childhood/Env/castle_gatehouse", new Vector2( 8.2f, 2.60f), 2.35f, -260, false);
        SpawnEnvProp(root, "Tower_CornerW", "Story/Childhood/Env/tower_purple_1", new Vector2(-12.4f, 3.05f), 2.45f, -245, false);
        SpawnEnvProp(root, "Spire_E", "Story/Childhood/Env/spire_gothic_1", new Vector2(12.2f, 3.05f), 2.35f, -245, false);

        SpawnEnvProp(root, "Banner_Ext1", "Story/Childhood/Env/banner_royal_crest", new Vector2(-5.5f, 2.15f), 1.75f, -230, false);
        SpawnEnvProp(root, "Banner_Ext2", "Story/Childhood/Env/banner_fleur_1", new Vector2( 5.4f, 2.15f), 1.75f, -230, false);
        SpawnEnvProp(root, "Flag_ExtW", "Story/Childhood/Env/flag_royal_1", new Vector2(-11.2f, 2.35f), 1.85f, -230, false);
        SpawnEnvProp(root, "Flag_ExtE", "Story/Childhood/Env/flag_royal_2", new Vector2( 11.2f, 2.35f), 1.85f, -230, false);

        // Penjaga Zirah di depan Gerbang Utama Istana
        SpawnEnvProp(root, "GateGuard_L", "Story/Childhood/Env/armor_guard_1", new Vector2(-1.55f, 1.65f), 1.80f, 0, true, -0.55f);
        SpawnEnvProp(root, "GateGuard_R", "Story/Childhood/Env/armor_guard_2", new Vector2( 1.55f, 1.65f), 1.80f, 0, true, -0.55f);

        // Penanda Gerbang Masuk Istana (muncul setelah Adegan 2 di Air Mancur)
        gateBeaconMarker = new GameObject("KeepGate_EnterMarker", typeof(TextMeshPro));
        gateBeaconMarker.transform.SetParent(root, false);
        gateBeaconMarker.transform.position = new Vector3(0.0f, 2.45f, 0f);
        var gTmp = gateBeaconMarker.GetComponent<TextMeshPro>();
        gTmp.text = "▲ MASUK KE DALAM ISTANA ▲";
        gTmp.fontSize = 3.0f;
        gTmp.fontStyle = FontStyles.Bold;
        gTmp.alignment = TextAlignmentOptions.Center;
        gTmp.color = new Color(1f, 0.88f, 0.42f, 1f);
        gTmp.outlineWidth = 0.25f;
        gTmp.outlineColor = new Color32(18, 8, 36, 255);
        gateBeaconMarker.GetComponent<MeshRenderer>().sortingOrder = 220;
        gateBeaconMarker.SetActive(false);

        // Sayap Kiri Halaman: Kereta, Taman Pagar Ungu, Gazebo & Lapangan Latihan (Spot 0)
        SpawnEnvProp(root, "RoyalCarriage", "Story/Childhood/Env/carriage_royal", new Vector2(-11.8f, 0.45f), 2.05f, 0, true, -0.55f);
        SpawnEnvProp(root, "NoticeBoard", "Story/Childhood/Env/notice_board", new Vector2(-12.2f, -2.85f), 1.85f, 0, true, -0.45f);
        SpawnEnvProp(root, "GardenGazebo", "Story/Childhood/Env/gazebo_stone", new Vector2(-9.5f, 0.95f), 2.10f, 0, true, -0.95f);
        SpawnEnvProp(root, "Hedge_TL", "Story/Childhood/Env/hedge_tl", new Vector2(-10.8f, -2.45f), 1.9f, 0, true, -0.4f);
        SpawnEnvProp(root, "Hedge_BR", "Story/Childhood/Env/hedge_br", new Vector2(-8.6f, -3.05f), 1.9f, 0, true, -0.4f);
        SpawnEnvProp(root, "Topiary_Lion", "Story/Childhood/Env/topiary_lion", new Vector2(-7.6f, 0.85f), 1.85f, 0, true, -0.4f);
        SpawnEnvProp(root, "FlowerBed_W1", "Story/Childhood/Env/flower_bed_long", new Vector2(-5.2f, 1.35f), 1.90f, 0, true, -0.35f);
        SpawnEnvProp(root, "FlowerBed_W2", "Story/Childhood/Env/flower_bed_sm_1", new Vector2(-7.0f, -3.15f), 1.85f, 0, true, -0.3f);

        SpawnEnvProp(root, "RoyalTent", "Story/Childhood/Env/tent_royal", new Vector2(-4.4f, 0.72f), 2.10f, 0, true, -0.75f);
        SpawnEnvProp(root, "Dummy_1", "Story/Childhood/Env/dummy_1", new Vector2(-6.2f, -0.48f), 1.80f, 0, true, -0.45f);
        SpawnEnvProp(root, "Dummy_2", "Story/Childhood/Env/dummy_2", new Vector2(-5.3f, -0.38f), 1.80f, 0, true, -0.50f);
        SpawnEnvProp(root, "Target_1", "Story/Childhood/Env/target_1", new Vector2(-2.9f, 0.65f), 1.80f, 0, true, -0.40f);
        SpawnEnvProp(root, "Rack_Swords", "Story/Childhood/Env/rack_swords", new Vector2(-3.1f, -0.28f), 1.80f, 0, true, -0.35f);
        SpawnEnvProp(root, "Rack_Spears", "Story/Childhood/Env/rack_spears", new Vector2(-2.2f, 0.45f), 1.80f, 0, true, -0.45f);
        SpawnEnvProp(root, "Barrels_W", "Story/Childhood/Env/barrels", new Vector2(-3.5f, -2.95f), 1.75f, 0, true, -0.3f);
        SpawnGlowProp(root, "Lamp_W", "Story/Childhood/Env/lamp_double", new Vector2(-7.3f, 0.15f), 1.95f, new Vector3(0f, 0.30f, 0f), new Color(0.75f, 0.38f, 1f, 0.38f));

        // Sayap Kanan Halaman: Alun-Alun Air Mancur & Patung Kerajaan (Spot 1)
        SpawnEnvProp(root, "RoyalFountain", "Story/Childhood/Env/fountain_purple", new Vector2(5.6f, -0.10f), 2.35f, 0, true, -0.85f);
        SpawnEnvProp(root, "Statue_King", "Story/Childhood/Env/statue_king", new Vector2(3.0f, 0.85f), 2.00f, 0, true, -0.85f);
        SpawnEnvProp(root, "Statue_Knight", "Story/Childhood/Env/statue_knight", new Vector2(8.2f, 0.85f), 2.00f, 0, true, -0.85f);
        SpawnEnvProp(root, "Statue_Griffin", "Story/Childhood/Env/statue_griffin", new Vector2(3.0f, -2.75f), 1.90f, 0, true, -0.75f);
        SpawnEnvProp(root, "Statue_Lion", "Story/Childhood/Env/statue_lion", new Vector2(8.2f, -2.85f), 1.90f, 0, true, -0.55f);
        SpawnEnvProp(root, "Bench_MidL", "Story/Childhood/Env/bench_stone", new Vector2(4.4f, -2.95f), 1.85f, 0, true, -0.3f);
        SpawnEnvProp(root, "Bench_MidR", "Story/Childhood/Env/bench_stone", new Vector2(6.8f, -2.95f), 1.85f, 0, true, -0.3f);
        SpawnEnvProp(root, "Well_Stone", "Story/Childhood/Env/well_stone", new Vector2(10.2f, -2.45f), 1.85f, 0, true, -0.55f);
        SpawnEnvProp(root, "Sundial", "Story/Childhood/Env/sundial", new Vector2(10.2f, 0.45f), 1.85f, 0, true, -0.45f);
        SpawnGlowProp(root, "Lamp_PlazaL", "Story/Childhood/Env/lamp_single", new Vector2(3.95f, 0.60f), 1.95f, new Vector3(0f, 0.30f, 0f), new Color(0.75f, 0.38f, 1f, 0.38f));
        SpawnGlowProp(root, "Lamp_PlazaR", "Story/Childhood/Env/lamp_single", new Vector2(7.25f, 0.60f), 1.95f, new Vector3(0f, 0.30f, 0f), new Color(0.75f, 0.38f, 1f, 0.38f));

        // Pagar Selatan Halaman Luar
        SpawnEnvProp(root, "Gate_South_Main", "Story/Childhood/Env/gate_ornate_lamps", new Vector2(0.0f, -3.95f), 2.2f, 180, false);
        SpawnEnvProp(root, "Fence_SW1", "Story/Childhood/Env/fence_iron", new Vector2(-5.2f, -4.05f), 2.1f, 180, false);
        SpawnEnvProp(root, "Fence_SW2", "Story/Childhood/Env/fence_iron", new Vector2(-10.0f, -4.05f), 2.1f, 180, false);
        SpawnEnvProp(root, "Balustrade_SE1", "Story/Childhood/Env/balustrade_fl_1", new Vector2(5.2f, -4.05f), 2.0f, 180, false);
        SpawnEnvProp(root, "Balustrade_SE2", "Story/Childhood/Env/balustrade_fl_2", new Vector2(8.6f, -4.05f), 2.0f, 180, false);
    }

    // =========================================================================
    // 2. DALAM ISTANA (INDOOR PALACE GRAND HALL & THRONE ROOM)
    // =========================================================================
    private void BuildInteriorPalace()
    {
        interiorRoot = new GameObject("Area2_DalamIstana");
        Transform root = interiorRoot.transform;

        // Latar gelap pekat di luar dinding ruangan (ciri khas ruangan dalam istana)
        var bgGo = new GameObject("InteriorDarkBackdrop");
        bgGo.transform.SetParent(root, false);
        bgGo.transform.position = new Vector3(0f, 0f, 5f);
        bgGo.transform.localScale = new Vector3(54f, 28f, 1f);
        interiorBackdropSr = bgGo.AddComponent<SpriteRenderer>();
        interiorBackdropSr.sprite = CreateSolidSprite();
        interiorBackdropSr.color = new Color(0.04f, 0.02f, 0.08f, 1f);
        interiorBackdropSr.sortingOrder = -500;

        // Lantai Marmer Dalam Istana + Ukiran Emas Kerajaan (ZERO rumput/batu luar!)
        Sprite tileMarble = Resources.Load<Sprite>("Story/Childhood/Env/tile_marble_check");
        Sprite tileBorder = Resources.Load<Sprite>("Story/Childhood/Env/tile_carpet_border");
        Sprite tileCrestAu = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_gold");

        const float stepX = 1.98f;
        const float stepY = 1.65f;
        for (int ix = -5; ix <= 5; ix++)
        {
            float gx = ix * stepX;
            for (int iy = -2; iy <= 1; iy++)
            {
                float gy = iy * stepY - 0.15f;
                Sprite spr = tileMarble;
                if (Mathf.Abs(ix) <= 1 && iy >= -1)
                    spr = tileCrestAu ?? tileMarble;
                else if (Mathf.Abs(ix) == 2 || iy == -2)
                    spr = tileBorder ?? tileMarble;

                if (spr == null) continue;
                var tGo = new GameObject("IndoorFloorTile");
                tGo.transform.SetParent(root, false);
                tGo.transform.position = new Vector3(gx, gy, 0f);
                tGo.transform.localScale = new Vector3(2.10f, 2.10f, 1f);
                var tsr = tGo.AddComponent<SpriteRenderer>();
                tsr.sprite = spr;
                tsr.sortingOrder = -420;
            }
        }

        // Karpet Beludru Merah-Ungu: Jalur Tengah ke Tahta + Jalur Sayap Kiri/Kanan
        Sprite carpetCrimson = Resources.Load<Sprite>("Story/Childhood/Env/carpet_crimson");
        Sprite carpetPurple  = Resources.Load<Sprite>("Story/Childhood/Env/carpet_purple");
        Sprite runnerCrimson = Resources.Load<Sprite>("Story/Childhood/Env/carpet_runner_crimson");
        Sprite runnerPurple  = Resources.Load<Sprite>("Story/Childhood/Env/carpet_runner_purple");

        if (carpetCrimson != null)
        {
            for (float cy = -2.9f; cy <= 1.0f; cy += 1.55f)
            {
                var cGo = new GameObject("ThroneAxisCarpet");
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(0.0f, cy, 0f);
                cGo.transform.localScale = new Vector3(2.20f, 2.05f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpetCrimson;
                csr.sortingOrder = -355;
            }
        }
        if (runnerPurple != null)
        {
            for (float cx = -9.0f; cx <= -2.4f; cx += 2.2f)
            {
                var cGo = new GameObject("WestWingRunner");
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(cx, -0.75f, 0f);
                cGo.transform.localScale = new Vector3(2.25f, 2.25f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = runnerPurple;
                csr.sortingOrder = -360;
            }
        }
        if (runnerCrimson != null)
        {
            for (float cx = 2.4f; cx <= 9.0f; cx += 2.2f)
            {
                var cGo = new GameObject("EastWingRunner");
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(cx, -0.75f, 0f);
                cGo.transform.localScale = new Vector3(2.25f, 2.25f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = runnerCrimson;
                csr.sortingOrder = -360;
            }
        }

        // DINDING UTARA DALAM ISTANA (Kaca Patri, Tirai Merah/Ungu, Lengkungan Batu, Pilar Emas, & Ruang Tahta)
        // Latar dinding batu lengkung di belakang
        for (float wx = -9.6f; wx <= 9.6f; wx += 2.4f)
        {
            if (Mathf.Abs(wx) < 1.5f) continue; // Tengah ditempati Alcove Tahta
            SpawnEnvProp(root, "IndoorWallArch", "Story/Childhood/Env/double_arch_open", new Vector2(wx, 2.35f), 2.45f, -310, false);
        }

        // Alcove & Tahta Kerajaan tepat di tengah utara!
        SpawnEnvProp(root, "Throne_AlcoveDais", "Story/Childhood/Env/alcove_dais", new Vector2(0.0f, 2.40f), 2.55f, -260, false);
        SpawnEnvProp(root, "Royal_Throne", "Story/Childhood/Env/throne_royal", new Vector2(0.0f, 1.95f), 2.25f, 0, true, -0.85f);

        // Kaca Patri Bercahaya & Tirai Mewah di dinding utara
        SpawnGlowProp(root, "StainedGlass_L1", "Story/Childhood/Env/stained_glass_1", new Vector2(-4.2f, 2.65f), 2.10f, new Vector3(0f, -0.1f, 0f), new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(root, "StainedGlass_L2", "Story/Childhood/Env/stained_glass_2", new Vector2(-8.2f, 2.65f), 2.15f, new Vector3(0f, -0.1f, 0f), new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(root, "StainedGlass_R1", "Story/Childhood/Env/stained_glass_1", new Vector2( 4.2f, 2.65f), 2.10f, new Vector3(0f, -0.1f, 0f), new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(root, "StainedGlass_R2", "Story/Childhood/Env/stained_glass_2", new Vector2( 8.2f, 2.65f), 2.15f, new Vector3(0f, -0.1f, 0f), new Color(0.68f, 0.35f, 1f, 0.45f));

        SpawnEnvProp(root, "Curtain_L1", "Story/Childhood/Env/curtain_crimson", new Vector2(-6.2f, 2.55f), 2.15f, -235, false);
        SpawnEnvProp(root, "Curtain_R1", "Story/Childhood/Env/curtain_purple", new Vector2( 6.2f, 2.55f), 2.15f, -235, false);
        SpawnEnvProp(root, "Banner_ThroneL", "Story/Childhood/Env/banner_royal_crest", new Vector2(-2.2f, 2.55f), 1.70f, -230, false);
        SpawnEnvProp(root, "Banner_ThroneR", "Story/Childhood/Env/banner_royal_crest", new Vector2( 2.2f, 2.55f), 1.70f, -230, false);
        SpawnEnvProp(root, "WallShield_L", "Story/Childhood/Env/wall_shield_purple", new Vector2(-10.1f, 2.55f), 1.85f, -230, false);
        SpawnEnvProp(root, "WallShield_R", "Story/Childhood/Env/wall_shield_purple", new Vector2( 10.1f, 2.55f), 1.85f, -230, false);

        // Pilar Emas Kerajaan berjajar rapi sepanjang aula
        SpawnEnvProp(root, "Pillar_In_NL1", "Story/Childhood/Env/pillar_gold_3", new Vector2(-3.0f, 1.85f), 2.10f, 0, true, -0.95f);
        SpawnEnvProp(root, "Pillar_In_NR1", "Story/Childhood/Env/pillar_gold_3", new Vector2( 3.0f, 1.85f), 2.10f, 0, true, -0.95f);
        SpawnEnvProp(root, "Pillar_In_NL2", "Story/Childhood/Env/pillar_gold_1", new Vector2(-7.0f, 1.85f), 2.10f, 0, true, -0.95f);
        SpawnEnvProp(root, "Pillar_In_NR2", "Story/Childhood/Env/pillar_gold_2", new Vector2( 7.0f, 1.85f), 2.10f, 0, true, -0.95f);
        SpawnEnvProp(root, "Pillar_CornerWL", "Story/Childhood/Env/pillar_gold_2", new Vector2(-11.4f, 1.85f), 2.15f, 0, true, -0.95f);
        SpawnEnvProp(root, "Pillar_CornerER", "Story/Childhood/Env/pillar_gold_1", new Vector2( 11.4f, 1.85f), 2.15f, 0, true, -0.95f);

        // Lampu Gantung Kristal Ungu (Chandeliers)
        SpawnGlowProp(root, "Chandelier_W", "Story/Childhood/Env/chandelier_purple", new Vector2(-5.2f, 2.65f), 2.05f, new Vector3(0f, -0.15f, 0f), new Color(0.85f, 0.45f, 1f, 0.45f));
        SpawnGlowProp(root, "Chandelier_E", "Story/Childhood/Env/chandelier_purple", new Vector2( 5.2f, 2.65f), 2.05f, new Vector3(0f, -0.15f, 0f), new Color(0.85f, 0.45f, 1f, 0.45f));

        // Pengawal Zirah & Patung Singa/Griffin di depan Tahta
        SpawnEnvProp(root, "ThroneGriffin_L", "Story/Childhood/Env/statue_griffin_l", new Vector2(-1.65f, 1.45f), 1.95f, 0, true, -0.55f);
        SpawnEnvProp(root, "ThroneGriffin_R", "Story/Childhood/Env/statue_griffin_r", new Vector2( 1.65f, 1.45f), 1.95f, 0, true, -0.55f);
        SpawnEnvProp(root, "ThroneBrazier_L", "Story/Childhood/Env/brazier_bowl_1", new Vector2(-1.55f, 0.15f), 1.85f, 0, true, -0.35f);
        SpawnEnvProp(root, "ThroneBrazier_R", "Story/Childhood/Env/brazier_bowl_1", new Vector2( 1.55f, 0.15f), 1.85f, 0, true, -0.35f);
        SpawnEnvProp(root, "HallArmor_L1", "Story/Childhood/Env/armor_guard_1", new Vector2(-2.25f, -0.65f), 1.85f, 0, true, -0.55f);
        SpawnEnvProp(root, "HallArmor_R1", "Story/Childhood/Env/armor_guard_2", new Vector2( 2.25f, -0.65f), 1.85f, 0, true, -0.55f);
        SpawnEnvProp(root, "HallArmor_L2", "Story/Childhood/Env/armor_guard_3", new Vector2(-2.25f, -2.35f), 1.85f, 0, true, -0.55f);
        SpawnEnvProp(root, "HallArmor_R2", "Story/Childhood/Env/armor_guard_1", new Vector2( 2.25f, -2.35f), 1.85f, 0, true, -0.55f);

        // SAYAP BARAT DALAM ISTANA: Aula Perjamuan & Perpustakaan Kerajaan
        SpawnEnvProp(root, "BanquetTable_N", "Story/Childhood/Env/table_banquet_chairs", new Vector2(-6.6f, 0.45f), 2.15f, 0, true, -0.55f);
        SpawnEnvProp(root, "Table_Purple_S", "Story/Childhood/Env/table_purple_cloth", new Vector2(-6.6f, -2.15f), 2.10f, 0, true, -0.40f);
        SpawnEnvProp(root, "BookPedestal_1", "Story/Childhood/Env/book_pedestal_1", new Vector2(-9.8f, 0.65f), 1.85f, 0, true, -0.35f);
        SpawnEnvProp(root, "BookPedestal_2", "Story/Childhood/Env/book_pedestal_2", new Vector2(-9.8f, -0.55f), 1.85f, 0, true, -0.35f);
        SpawnEnvProp(root, "RoyalChest_W", "Story/Childhood/Env/chest_gold", new Vector2(-10.2f, -2.45f), 1.95f, 0, true, -0.35f);
        SpawnEnvProp(root, "Plant_W1", "Story/Childhood/Env/plant_indoor_tall", new Vector2(-10.8f, 1.30f), 1.85f, 0, true, -0.55f);
        SpawnEnvProp(root, "Plant_W2", "Story/Childhood/Env/plant_indoor_1", new Vector2(-4.1f, -2.65f), 1.80f, 0, true, -0.35f);
        SpawnGlowProp(root, "Candelabra_W", "Story/Childhood/Env/candelabra", new Vector2(-4.4f, 1.25f), 1.95f, new Vector3(0f, 0.25f, 0f), new Color(1f, 0.72f, 0.92f, 0.35f));

        // SAYAP TIMUR DALAM ISTANA: Tangga Agung Menuju Balkon Atas & Ruang Pusaka
        SpawnEnvProp(root, "GrandStair_Indoor", "Story/Childhood/Env/grand_stair_purple", new Vector2(8.2f, 0.95f), 2.25f, 0, true, -0.95f);
        SpawnEnvProp(root, "Table_East", "Story/Childhood/Env/table_purple_cloth", new Vector2(6.6f, -2.15f), 2.10f, 0, true, -0.40f);
        SpawnEnvProp(root, "BookPedestal_E", "Story/Childhood/Env/book_pedestal_1", new Vector2(4.2f, -2.60f), 1.85f, 0, true, -0.35f);
        SpawnEnvProp(root, "RoyalChest_E", "Story/Childhood/Env/chest_gold", new Vector2(10.2f, -2.45f), 1.95f, 0, true, -0.35f);
        SpawnEnvProp(root, "Plant_E1", "Story/Childhood/Env/plant_indoor_2", new Vector2(10.7f, -0.95f), 1.80f, 0, true, -0.35f);
        SpawnGlowProp(root, "Candelabra_E", "Story/Childhood/Env/candelabra", new Vector2(4.4f, 1.25f), 1.95f, new Vector3(0f, 0.25f, 0f), new Color(1f, 0.72f, 0.92f, 0.35f));

        // DINDING SELATAN DALAM ISTANA (Pintu Keluar ke Halaman Istana di tengah + Balustrade)
        SpawnEnvProp(root, "SouthDoor_Arch", "Story/Childhood/Env/arch_stone_open", new Vector2(0.0f, -3.75f), 2.15f, 190, false);
        SpawnEnvProp(root, "SouthRail_L1", "Story/Childhood/Env/balustrade_long", new Vector2(-3.8f, -3.85f), 2.2f, 190, false);
        SpawnEnvProp(root, "SouthRail_L2", "Story/Childhood/Env/balustrade_long", new Vector2(-8.2f, -3.85f), 2.2f, 190, false);
        SpawnEnvProp(root, "SouthRail_R1", "Story/Childhood/Env/balustrade_long", new Vector2( 3.8f, -3.85f), 2.2f, 190, false);
        SpawnEnvProp(root, "SouthRail_R2", "Story/Childhood/Env/balustrade_long", new Vector2( 8.2f, -3.85f), 2.2f, 190, false);

        // Rift Kehancuran di atas Tahta Kerajaan (muncul saat Adegan 3!)
        riftVortexRoot = new GameObject("Throne_CataclysmRift");
        riftVortexRoot.transform.SetParent(root, false);
        riftVortexRoot.transform.position = new Vector3(0.0f, 2.05f, 0f);

        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var rGo = new GameObject("RiftCircle");
            rGo.transform.SetParent(riftVortexRoot.transform, false);
            rGo.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            var sr = rGo.AddComponent<SpriteRenderer>();
            sr.sprite = runicSpr;
            sr.color = new Color(0.95f, 0.30f, 0.75f, 0.90f);
            sr.sortingOrder = 60;
            riftSpins.Add(rGo.transform);
        }
        if (vortexSpr != null)
        {
            var vGo = new GameObject("RiftSwirl");
            vGo.transform.SetParent(riftVortexRoot.transform, false);
            vGo.transform.localScale = new Vector3(1.35f, 1.55f, 1f);
            var sr = vGo.AddComponent<SpriteRenderer>();
            sr.sprite = vortexSpr;
            sr.color = new Color(0.88f, 0.25f, 1f, 0.95f);
            sr.sortingOrder = 61;
            riftSpins.Add(vGo.transform);
        }
        riftVortexRoot.SetActive(false);

        // Partikel Cahaya Ungu Hangat untuk kedua area
        Sprite glowSpr = GetRadialGlowSprite();
        for (int i = 0; i < 20; i++)
        {
            var pGo = new GameObject("PalaceMote_" + i);
            Vector3 pPos = new Vector3(Random.Range(-11.5f, 11.5f), Random.Range(-3.0f, 2.0f), 0f);
            pGo.transform.position = pPos;
            float sz = Random.Range(0.14f, 0.26f);
            pGo.transform.localScale = new Vector3(sz, sz, 1f);
            var psr = pGo.AddComponent<SpriteRenderer>();
            psr.sprite = glowSpr;
            psr.color = new Color(0.88f, 0.65f, 1f, Random.Range(0.40f, 0.80f));
            psr.sortingOrder = 120;
            moteTransforms.Add(pGo.transform);
            moteBasePos.Add(pPos);
        }
    }

    private void SpawnGlowProp(Transform parent, string name, string path, Vector2 pos, float scale, Vector3 haloLocalOffset, Color haloColor)
    {
        Transform tr = SpawnEnvProp(parent, name, path, pos, scale, 0, true, -0.70f);
        if (tr == null) return;

        var halo = new GameObject("PropHalo");
        halo.transform.SetParent(tr, false);
        halo.transform.localPosition = haloLocalOffset;
        halo.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
        var hsr = halo.AddComponent<SpriteRenderer>();
        hsr.sprite = GetRadialGlowSprite();
        hsr.color = haloColor;
        hsr.sortingOrder = -220;
        pulseGlows.Add(hsr);
    }

    private Transform SpawnEnvProp(Transform parent, string name, string path, Vector2 pos, float scale, int fixedOrder, bool useYSort, float footOffset = 0f)
    {
        Sprite spr = Resources.Load<Sprite>(path);
        if (spr == null) return null;

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;

        if (useYSort)
        {
            var ys = go.AddComponent<YSortSprite>();
            ys.Configure(footOffset, fixedOrder, false);
        }
        else
        {
            sr.sortingOrder = fixedOrder;
        }
        return go.transform;
    }

    // =========================================================================
    // YOUNG AETHER & YOUNG ELORA
    // =========================================================================
    private void BuildYoungAether()
    {
        var go = new GameObject("YoungAether");
        playerTr = go.transform;
        playerTr.position = new Vector3(-11.0f, -1.70f, 0f);
        playerTr.localScale = new Vector3(0.88f, 0.88f, 1f);

        playerSr = go.AddComponent<SpriteRenderer>();
        playerSr.sprite = sprAetherFront;

        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.95f, 5, true);

        var sh = new GameObject("Shadow");
        sh.transform.SetParent(playerTr, false);
        sh.transform.localPosition = new Vector3(0f, -0.98f, 0f);
        sh.transform.localScale = new Vector3(1.1f, 0.34f, 1f);
        var shSr = sh.AddComponent<SpriteRenderer>();
        shSr.sprite = GetRadialGlowSprite();
        shSr.color = new Color(0.05f, 0.02f, 0.12f, 0.65f);
        shSr.sortingOrder = -290;
    }

    private void BuildYoungElora()
    {
        var go = new GameObject("YoungElora");
        eloraTr = go.transform;
        eloraTr.position = new Vector3(spotGardenTraining.x, spotGardenTraining.y, 0f);
        eloraTr.localScale = new Vector3(0.86f, 0.86f, 1f);

        eloraSr = go.AddComponent<SpriteRenderer>();
        eloraSr.sprite = sprEloraFront;

        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.95f, 4, true);

        var sh = new GameObject("Shadow");
        sh.transform.SetParent(eloraTr, false);
        sh.transform.localPosition = new Vector3(0f, -0.98f, 0f);
        sh.transform.localScale = new Vector3(1.1f, 0.34f, 1f);
        var shSr = sh.AddComponent<SpriteRenderer>();
        shSr.sprite = GetRadialGlowSprite();
        shSr.color = new Color(0.05f, 0.02f, 0.12f, 0.62f);
        shSr.sortingOrder = -290;

        eloraPromptMarker = new GameObject("Marker_Talk", typeof(TextMeshPro));
        eloraPromptMarker.transform.SetParent(eloraTr, false);
        eloraPromptMarker.transform.localPosition = new Vector3(0f, 1.52f, 0f);
        var tmp = eloraPromptMarker.GetComponent<TextMeshPro>();
        tmp.text = "✦ ! ✦";
        tmp.fontSize = 3.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.86f, 0.42f, 1f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(25, 10, 45, 255);
        eloraPromptMarker.GetComponent<MeshRenderer>().sortingOrder = 200;
    }

    // =========================================================================
    // HUD
    // =========================================================================
    private void BuildHUD()
    {
        var cgo = new GameObject("Canvas_FlashbackHUD");
        hudCanvas = cgo.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 110;
        var sc = cgo.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        TMP_FontAsset tmpFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite btnSpr = Resources.Load<Sprite>("UI/btn_fantasy_normal");

        // Objective Banner (Top Center)
        var objGo = new GameObject("ObjBanner", typeof(RectTransform), typeof(Image));
        objGo.transform.SetParent(hudCanvas.transform, false);
        var ort = objGo.GetComponent<RectTransform>();
        ort.anchorMin = new Vector2(0.5f, 1f);
        ort.anchorMax = new Vector2(0.5f, 1f);
        ort.pivot = new Vector2(0.5f, 1f);
        ort.anchoredPosition = new Vector2(0f, -18f);
        ort.sizeDelta = new Vector2(720f, 44f);
        objGo.GetComponent<Image>().color = new Color(0.08f, 0.04f, 0.16f, 0.88f);
        var outl = objGo.AddComponent<Outline>();
        outl.effectColor = new Color(0.75f, 0.45f, 1f, 0.92f);
        outl.effectDistance = new Vector2(1.5f, -1.5f);

        var tGo = new GameObject("TxtObj", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGo.transform.SetParent(objGo.transform, false);
        var trt = tGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(16f, 2f);
        trt.offsetMax = new Vector2(-16f, -2f);
        txtObjective = tGo.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) txtObjective.font = tmpFont;
        txtObjective.fontSize = 16f;
        txtObjective.fontStyle = FontStyles.Bold;
        txtObjective.alignment = TextAlignmentOptions.Center;
        txtObjective.color = new Color(0.96f, 0.90f, 1f, 1f);

        // Area Badge (Top-Left: Halaman Istana vs Dalam Istana)
        var badgeGo = new GameObject("ZoneBadge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(hudCanvas.transform, false);
        var brt = badgeGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(22f, -18f);
        brt.sizeDelta = new Vector2(360f, 44f);
        badgeGo.GetComponent<Image>().color = new Color(0.08f, 0.04f, 0.17f, 0.88f);
        var bOut = badgeGo.AddComponent<Outline>();
        bOut.effectColor = new Color(0.95f, 0.78f, 0.35f, 0.88f);
        bOut.effectDistance = new Vector2(1.3f, -1.3f);

        var btGo = new GameObject("TxtZone", typeof(RectTransform), typeof(TextMeshProUGUI));
        btGo.transform.SetParent(badgeGo.transform, false);
        var btrt = btGo.GetComponent<RectTransform>();
        btrt.anchorMin = Vector2.zero;
        btrt.anchorMax = Vector2.one;
        btrt.offsetMin = new Vector2(12f, 2f);
        btrt.offsetMax = new Vector2(-12f, -2f);
        txtZoneBadge = btGo.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) txtZoneBadge.font = tmpFont;
        txtZoneBadge.fontSize = 14f;
        txtZoneBadge.fontStyle = FontStyles.Bold;
        txtZoneBadge.alignment = TextAlignmentOptions.Center;
        txtZoneBadge.color = new Color(1f, 0.88f, 0.45f, 1f);
        txtZoneBadge.text = "✦ HALAMAN ISTANA ASTERIA ✦";

        // Controls Hint under Zone Badge
        var hintGo = new GameObject("HintBox", typeof(RectTransform), typeof(Image));
        hintGo.transform.SetParent(hudCanvas.transform, false);
        var hrt = hintGo.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(0f, 1f);
        hrt.pivot = new Vector2(0f, 1f);
        hrt.anchoredPosition = new Vector2(22f, -68f);
        hrt.sizeDelta = new Vector2(360f, 32f);
        hintGo.GetComponent<Image>().color = new Color(0.06f, 0.03f, 0.14f, 0.76f);

        var htGo = new GameObject("TxtHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        htGo.transform.SetParent(hintGo.transform, false);
        var htrt = htGo.GetComponent<RectTransform>();
        htrt.anchorMin = Vector2.zero;
        htrt.anchorMax = Vector2.one;
        htrt.offsetMin = new Vector2(10f, 2f);
        htrt.offsetMax = new Vector2(-10f, -2f);
        txtHint = htGo.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) txtHint.font = tmpFont;
        txtHint.fontSize = 12.5f;
        txtHint.fontStyle = FontStyles.Bold;
        txtHint.alignment = TextAlignmentOptions.Center;
        txtHint.color = new Color(0.88f, 0.84f, 0.98f, 1f);
        txtHint.text = "Gerak: WASD / Panah  •  Hampiri Elora";

        // Skip Button (Top Right)
        var skipGo = new GameObject("BtnSkipPrologue", typeof(RectTransform), typeof(Image), typeof(Button));
        skipGo.transform.SetParent(hudCanvas.transform, false);
        var srt = skipGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(1f, 1f);
        srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(1f, 1f);
        srt.anchoredPosition = new Vector2(-22f, -18f);
        srt.sizeDelta = new Vector2(190f, 38f);
        var sImg = skipGo.GetComponent<Image>();
        if (btnSpr != null) { sImg.sprite = btnSpr; sImg.type = Image.Type.Sliced; }
        sImg.color = new Color(0.24f, 0.15f, 0.36f, 0.90f);
        skipGo.GetComponent<Button>().onClick.AddListener(SkipToStage1Prologue);

        var stGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
        stGo.transform.SetParent(skipGo.transform, false);
        var stRT = stGo.GetComponent<RectTransform>();
        stRT.anchorMin = Vector2.zero;
        stRT.anchorMax = Vector2.one;
        stRT.offsetMin = Vector2.zero;
        stRT.offsetMax = Vector2.zero;
        var stTmp = stGo.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) stTmp.font = tmpFont;
        stTmp.fontSize = 13f;
        stTmp.fontStyle = FontStyles.Bold;
        stTmp.alignment = TextAlignmentOptions.Center;
        stTmp.color = new Color(0.96f, 0.90f, 0.72f, 1f);
        stTmp.text = "LEWATI PROLOG [ESC]";

        // Screen Fade Overlay
        var fGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
        fGo.transform.SetParent(hudCanvas.transform, false);
        var frt = fGo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        fadeOverlay = fGo.GetComponent<Image>();
        fadeOverlay.color = new Color(0.04f, 0.02f, 0.08f, 1f);
        fadeOverlay.raycastTarget = false;

        // Title Card
        titleCardRoot = new GameObject("TitleCard", typeof(RectTransform));
        titleCardRoot.transform.SetParent(hudCanvas.transform, false);
        var tcrt = titleCardRoot.GetComponent<RectTransform>();
        tcrt.anchorMin = Vector2.zero;
        tcrt.anchorMax = Vector2.one;
        tcrt.offsetMin = Vector2.zero;
        tcrt.offsetMax = Vector2.zero;

        var tmGo = new GameObject("MainTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tmGo.transform.SetParent(titleCardRoot.transform, false);
        var tmRT = tmGo.GetComponent<RectTransform>();
        tmRT.anchorMin = new Vector2(0.5f, 0.5f);
        tmRT.anchorMax = new Vector2(0.5f, 0.5f);
        tmRT.sizeDelta = new Vector2(1100f, 90f);
        tmRT.anchoredPosition = new Vector2(0f, 28f);
        txtTitleMain = tmGo.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) txtTitleMain.font = tmpFont;
        txtTitleMain.fontSize = 54f;
        txtTitleMain.fontStyle = FontStyles.Bold;
        txtTitleMain.alignment = TextAlignmentOptions.Center;
        txtTitleMain.color = new Color(0.95f, 0.84f, 1f, 0f);
        txtTitleMain.characterSpacing = 6f;
        txtTitleMain.text = "BORN AFTER THE END";

        var tsGo = new GameObject("SubTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tsGo.transform.SetParent(titleCardRoot.transform, false);
        var tsRT = tsGo.GetComponent<RectTransform>();
        tsRT.anchorMin = new Vector2(0.5f, 0.5f);
        tsRT.anchorMax = new Vector2(0.5f, 0.5f);
        tsRT.sizeDelta = new Vector2(1000f, 50f);
        tsRT.anchoredPosition = new Vector2(0f, -36f);
        txtTitleSub = tsGo.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) txtTitleSub.font = tmpFont;
        txtTitleSub.fontSize = 22f;
        txtTitleSub.fontStyle = FontStyles.Italic;
        txtTitleSub.alignment = TextAlignmentOptions.Center;
        txtTitleSub.color = new Color(1f, 0.85f, 0.45f, 0f);
        txtTitleSub.text = "Echoes of the Last Flame  •  Sepuluh Tahun Kemudian";
        titleCardRoot.SetActive(false);
    }

    // =========================================================================
    // ZONE TRANSITION (HALAMAN ISTANA <-> DALAM ISTANA)
    // =========================================================================
    private void SetZoneActive(bool inside, bool instant)
    {
        isInsidePalace = inside;
        if (courtyardRoot != null) courtyardRoot.SetActive(!inside);
        if (interiorRoot != null) interiorRoot.SetActive(inside);

        if (mainCam != null)
        {
            mainCam.backgroundColor = inside
                ? new Color(0.04f, 0.02f, 0.08f, 1f)
                : new Color(0.11f, 0.08f, 0.22f, 1f);
        }

        if (txtZoneBadge != null)
        {
            txtZoneBadge.text = inside
                ? "✦ DALAM ISTANA • AULA & TAHTA ✦"
                : "✦ HALAMAN ISTANA ASTERIA ✦";
        }
    }

    private IEnumerator TransitionToInteriorPalaceRoutine()
    {
        isCutscene = true;
        AudioClip chime = Resources.Load<AudioClip>("Audio/star_1");
        if (chime != null && sfxSource != null) sfxSource.PlayOneShot(chime, 0.75f);

        yield return FadeScreenRoutine(0f, 1f, 0.42f);

        SetZoneActive(inside: true, instant: false);
        playerTr.position = new Vector3(0.0f, -2.65f, 0f);
        lastFacing = Vector2.up;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(spotThroneRoom.x, spotThroneRoom.y, 0f);
            if (eloraSr != null) eloraSr.sprite = sprEloraFront;
            if (eloraPromptMarker != null) eloraPromptMarker.SetActive(true);
        }

        if (mainCam != null)
            mainCam.transform.position = new Vector3(0f, -0.35f, -10f);

        yield return FadeScreenRoutine(1f, 0f, 0.45f);

        txtObjective.text = "Dalam Istana (3 / 3)  •  Temui Elora di Depan Tahta Kerajaan";
        isCutscene = false;
    }

    private IEnumerator TransitionBackToCourtyardRoutine()
    {
        isCutscene = true;
        yield return FadeScreenRoutine(0f, 1f, 0.35f);

        SetZoneActive(inside: false, instant: false);
        playerTr.position = new Vector3(0.0f, 0.85f, 0f);
        lastFacing = Vector2.down;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null) eloraTr.gameObject.SetActive(false);
        if (mainCam != null)
            mainCam.transform.position = new Vector3(0f, 0.35f, -10f);

        yield return FadeScreenRoutine(1f, 0f, 0.35f);
        isCutscene = false;
    }

    // =========================================================================
    // STORY & GAMEPLAY LOOP
    // =========================================================================
    private IEnumerator OpeningSequenceRoutine()
    {
        isCutscene = true;
        yield return FadeScreenRoutine(1f, 0f, 0.8f);

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "NARASI",
                "Dahulu kala, sebelum dunia retak menjadi abu dan bayangan... halaman Istana Asteria masih penuh lentera ungu dan tawa keluarga kerajaan.",
                null,
                "Halaman Istana Asteria  •  Sepuluh Tahun Lalu",
                new Color(0.52f, 0.32f, 0.82f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_running",
                voicePitch: 0.95f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Waktu itu aku belum punya pedang sungguhan, belum mengerti arti kehilangan... dan kukira hari esok selalu datang dengan sendirinya.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Ingatan Awal",
                new Color(0.45f, 0.35f, 0.88f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.15f)
        });

        txtObjective.text = "Halaman Istana (1 / 3)  •  Temui Elora di Taman & Lapangan Latihan";
        isCutscene = false;
    }

    private void Update()
    {
        float t = Time.time;

        for (int i = 0; i < moteTransforms.Count; i++)
        {
            var pt = moteTransforms[i];
            if (pt == null) continue;
            Vector3 b = moteBasePos[i];
            pt.position = b + new Vector3(
                Mathf.Sin(t * 0.7f + i * 0.8f) * 0.60f,
                Mathf.Cos(t * 0.55f + i * 1.1f) * 0.35f,
                0f);
        }

        for (int i = 0; i < pulseGlows.Count; i++)
        {
            var g = pulseGlows[i];
            if (g == null || !g.gameObject.activeInHierarchy) continue;
            Color c = g.color;
            c.a = 0.28f + 0.14f * Mathf.Sin(t * 3.1f + i * 1.4f);
            g.color = c;
        }

        for (int i = 0; i < riftSpins.Count; i++)
        {
            if (riftSpins[i] != null)
                riftSpins[i].Rotate(0f, 0f, (i % 2 == 0 ? 95f : -160f) * Time.deltaTime);
        }

        if (eloraPromptMarker != null && eloraPromptMarker.activeInHierarchy)
            eloraPromptMarker.transform.localPosition = new Vector3(0f, 1.52f + Mathf.Sin(t * 3.8f) * 0.08f, 0f);

        if (gateBeaconMarker != null && gateBeaconMarker.activeInHierarchy)
            gateBeaconMarker.transform.position = new Vector3(0.0f, 2.45f + Mathf.Sin(t * 3.5f) * 0.08f, 0f);

        if (Input.GetKeyDown(KeyCode.Escape) && !isCutscene)
        {
            SkipToStage1Prologue();
            return;
        }

        UpdateCameraFollow();

        if (isCutscene || playerTr == null) return;

        HandleMovement();
        CheckZoneTransitionsAndStory();
    }

    private void HandleMovement()
    {
        float h = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                - (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A) ? 1f : 0f);
        float v = (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W) ? 1f : 0f)
                - (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S) ? 1f : 0f);

        Vector2 dir = new Vector2(h, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        Vector3 nextPos = playerTr.position + new Vector3(dir.x, dir.y, 0f) * MoveSpeed * Time.deltaTime;
        if (!isInsidePalace)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, OutMinX, OutMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, OutMinY, OutMaxY);
        }
        else
        {
            nextPos.x = Mathf.Clamp(nextPos.x, InMinX, InMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, InMinY, InMaxY);
        }
        playerTr.position = nextPos;

        bool moving = dir.sqrMagnitude > 0.01f;
        if (moving)
        {
            lastFacing = dir;
            walkAnimPhase += Time.deltaTime * 11f;
            float bob = Mathf.Abs(Mathf.Sin(walkAnimPhase)) * 0.07f;
            playerTr.localScale = new Vector3(0.88f, 0.88f + bob * 0.4f, 1f);
        }
        else
        {
            playerTr.localScale = Vector3.Lerp(playerTr.localScale, new Vector3(0.88f, 0.88f, 1f), Time.deltaTime * 10f);
        }

        UpdateKidSpriteDirection(lastFacing);
    }

    private void UpdateKidSpriteDirection(Vector2 dir)
    {
        if (playerSr == null) return;
        if (Mathf.Abs(dir.y) > Mathf.Abs(dir.x) * 1.15f)
        {
            playerSr.sprite = dir.y > 0f ? sprAetherBack : sprAetherFront;
            playerSr.flipX = false;
        }
        else if (Mathf.Abs(dir.x) > 0.1f)
        {
            playerSr.sprite = sprAetherSide != null ? sprAetherSide : sprAetherFront;
            playerSr.flipX = dir.x < 0f;
        }
        else
        {
            playerSr.sprite = sprAetherFront;
            playerSr.flipX = false;
        }
    }

    private void UpdateCameraFollow()
    {
        if (mainCam == null || playerTr == null) return;
        float tx, ty;
        if (!isInsidePalace)
        {
            tx = Mathf.Clamp(playerTr.position.x + 0.8f, -6.2f, 4.8f);
            ty = Mathf.Clamp(playerTr.position.y + 0.75f, -0.45f, 1.05f);
        }
        else
        {
            tx = Mathf.Clamp(playerTr.position.x, -4.0f, 4.0f);
            ty = Mathf.Clamp(playerTr.position.y + 0.55f, -0.55f, 0.90f);
        }
        mainCam.transform.position = Vector3.Lerp(
            mainCam.transform.position,
            new Vector3(tx, ty, -10f),
            Time.deltaTime * 5.2f);
    }

    private void CheckZoneTransitionsAndStory()
    {
        Vector2 pPos = playerTr.position;

        // 1. Cek Gerbang Masuk Halaman -> Dalam Istana (setelah Adegan 2 di Air Mancur)
        if (!isInsidePalace && storyStep >= 2)
        {
            bool atKeepDoor = Mathf.Abs(pPos.x - castleKeepDoorPos.x) <= 1.30f && pPos.y >= 1.28f;
            if (atKeepDoor)
            {
                storyStep = 3;
                if (gateBeaconMarker != null) gateBeaconMarker.SetActive(false);
                StartCoroutine(TransitionToInteriorPalaceRoutine());
                return;
            }
        }
        // Opsional: keluar kembali lewat pintu selatan jika belum memicu klimaks
        else if (isInsidePalace && storyStep == 3)
        {
            bool atSouthExit = Mathf.Abs(pPos.x - interiorSouthDoorPos.x) <= 1.25f && pPos.y <= -3.28f;
            if (atSouthExit)
            {
                StartCoroutine(TransitionBackToCourtyardRoutine());
                return;
            }
        }

        if (eloraTr == null || !eloraTr.gameObject.activeInHierarchy) return;
        float dist = Vector2.Distance(pPos, eloraTr.position);
        if (dist > 1.85f) return;

        if (!isInsidePalace && storyStep == 0)
            StartCoroutine(MemoryBeat1TrainingYardRoutine());
        else if (!isInsidePalace && storyStep == 1)
            StartCoroutine(MemoryBeat2FountainRoutine());
        else if (isInsidePalace && storyStep == 3)
            StartCoroutine(MemoryBeat3ThroneCollapseRoutine());
    }

    private IEnumerator MemoryBeat1TrainingYardRoutine()
    {
        isCutscene = true;
        storyStep = 1;
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Kak Aether! Boneka latihannya udah siap tuh di halaman—katanya ksatria istana paling hebat juga mulai dari pedang kayu. Ayo tanding lagi!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Halaman Istana — Lapangan Latihan",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_sparring",
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Ksatria sejati itu bukan yang pedangnya paling tajam, Elora. Tapi yang tahu siapa yang harus dijaga meski tangannya cuma memegang kayu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "Halaman Istana — Lapangan Latihan",
                new Color(0.45f, 0.35f, 0.88f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_sparring",
                voicePitch: 1.15f),
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Hmph, Kakak pintar banget memutar kata... Tapi lihat deh—pedang kayu ini nggak seberat wajah serius Kakak barusan!",
                "Story/Childhood/Chars/elora_kid_expr_shy",
                "Halaman Istana — Lapangan Latihan",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.25f)
        });

        yield return MoveEloraTo(spotFountainPlaza, 4.3f);
        txtObjective.text = "Halaman Istana (2 / 3)  •  Temui Elora di Alun-Alun Air Mancur";
        isCutscene = false;
    }

    private IEnumerator MemoryBeat2FountainRoutine()
    {
        isCutscene = true;
        storyStep = 2;
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Kak... kalau suatu hari langit di atas halaman istana ini berubah gelap dan semua lentera padam, kakak nggak bakal ninggalin aku sendirian, kan?",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Halaman Istana — Air Mancur Cahaya",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_sitting",
                voicePitch: 1.22f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Dengar ya, Elora. Kalau malam terasa terlalu gelap, jangan tutup matamu. Justru di gelap itulah bintang berani kelihatan.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Janji Di Bawah Langit Senja",
                new Color(0.45f, 0.35f, 0.88f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_headpat",
                voicePitch: 1.14f),
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Hehe... berarti selama aku masih bisa lihat Kak Aether, malamnya nggak pernah benar-benar gelap! Yuk kita masuk ke dalam istana—di ruang tahta hangat!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Janji Di Bawah Langit Senja",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_headpat",
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Baik. Masuklah duluan—takkan ada akhir yang boleh menyentuhmu sebelum aku berdiri di depanmu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "",
                new Color(0.45f, 0.35f, 0.88f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.12f)
        });

        // Elora berjalan masuk melalui Gerbang Utama Istana
        yield return MoveEloraTo(new Vector2(0.0f, 1.55f), 4.6f);
        if (eloraTr != null) eloraTr.gameObject.SetActive(false);
        if (gateBeaconMarker != null) gateBeaconMarker.SetActive(true);

        txtObjective.text = "Masuk melalui Gerbang Utama Istana di Utara (↑) ke Dalam Istana";
        isCutscene = false;
    }

    private IEnumerator MemoryBeat3ThroneCollapseRoutine()
    {
        isCutscene = true;
        storyStep = 4;
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        FaceEachOther();

        if (bgmSource != null)
        {
            bgmSource.Stop();
            if (bgmDarkCollapse != null)
            {
                bgmSource.clip = bgmDarkCollapse;
                bgmSource.volume = 0.50f;
                bgmSource.Play();
            }
        }

        AudioClip shockClip = Resources.Load<AudioClip>("Audio/star_3");
        if (shockClip != null && sfxSource != null) sfxSource.PlayOneShot(shockClip, 0.95f);

        if (riftVortexRoot != null) riftVortexRoot.SetActive(true);
        if (interiorBackdropSr != null) interiorBackdropSr.color = new Color(0.02f, 0.01f, 0.04f, 1f);
        StartCoroutine(ShakeCameraRoutine(0.22f, 0.55f));

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Kak Aether...! Kaca patri dan atap ruang tahta terbelah! Kenapa seluruh cahaya Istana Asteria tersedot ke pusaran di atas singgasana?!",
                "Story/Childhood/Chars/elora_kid_expr_shock",
                "Dalam Istana — Malam Kehancuran",
                new Color(0.95f, 0.28f, 0.42f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Lari ke belakangku, Elora! Pegang tanganku—JANGAN LEPASKAN!",
                "Story/Childhood/Chars/aether_kid_expr_angry",
                "Dalam Istana — Malam Kehancuran",
                new Color(0.85f, 0.25f, 0.45f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.18f),
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Maaf, Kak... Ternyata yang padam duluan bukan lenteranya, tapi waktuku. Kalau suatu hari kakak bangun di dunia yang sudah hancur... <color=#E2B8FF>jangan ikut berhenti bersama masa lalu, ya?</color>",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Kata Terakhir Di Ruang Tahta",
                new Color(0.82f, 0.35f, 0.95f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.20f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "ELORA—!!",
                "Story/Childhood/Chars/aether_kid_expr_pain",
                "",
                new Color(0.95f, 0.22f, 0.35f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.10f)
        });

        StartCoroutine(ShakeCameraRoutine(0.28f, 0.45f));
        if (eloraSr != null)
        {
            float t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                Color c = eloraSr.color;
                c.a = 1f - Mathf.Clamp01(t / 0.7f);
                eloraSr.color = c;
                yield return null;
            }
            eloraSr.gameObject.SetActive(false);
        }

        yield return FadeScreenRoutine(0f, 1f, 0.9f);

        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Orang-orang berjuang agar dunia tidak berakhir. Lucu ya... aku justru baru lahir—<color=#D8B4FE>setelah segalanya berakhir.</color>",
                "Stage1/aether_pixel_portrait",
                "Sepuluh Tahun Kemudian",
                new Color(0.55f, 0.28f, 0.92f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "AETHER",
                "Ruang tahta dan halaman istana tempat kita tertawa dulu kini tinggal reruntuhan dan bayangan. Tapi selama aku masih hidup... aku akan menjemput kembali gema yang tertinggal.",
                "Stage1/aether_pixel_portrait",
                "Echoes of the Last Flame",
                new Color(0.55f, 0.28f, 0.92f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f)
        });

        if (titleCardRoot != null)
        {
            titleCardRoot.SetActive(true);
            float tt = 0f;
            while (tt < 0.85f)
            {
                tt += Time.deltaTime;
                float a = Mathf.Clamp01(tt / 0.85f);
                txtTitleMain.color = new Color(0.95f, 0.84f, 1f, a);
                txtTitleSub.color  = new Color(1f, 0.85f, 0.45f, a);
                yield return null;
            }
            yield return new WaitForSeconds(1.8f);
            tt = 0f;
            while (tt < 0.6f)
            {
                tt += Time.deltaTime;
                float a = 1f - Mathf.Clamp01(tt / 0.6f);
                txtTitleMain.color = new Color(0.95f, 0.84f, 1f, a);
                txtTitleSub.color  = new Color(1f, 0.85f, 0.45f, a);
                yield return null;
            }
        }

        LoadNextStage();
    }

    private void FaceEachOther()
    {
        if (playerTr == null || eloraTr == null) return;
        float dx = eloraTr.position.x - playerTr.position.x;
        if (playerSr != null)
        {
            playerSr.sprite = sprAetherSide != null ? sprAetherSide : sprAetherFront;
            playerSr.flipX = dx < 0f;
        }
        if (eloraSr != null)
        {
            eloraSr.sprite = sprEloraSide != null ? sprEloraSide : sprEloraFront;
            eloraSr.flipX = dx > 0f;
        }
    }

    private IEnumerator MoveEloraTo(Vector2 target, float speed)
    {
        if (eloraTr == null) yield break;
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);

        while (Vector2.Distance(eloraTr.position, target) > 0.12f)
        {
            Vector2 cur = eloraTr.position;
            Vector2 to = (target - cur).normalized;
            eloraTr.position = Vector2.MoveTowards(cur, target, speed * Time.deltaTime);

            if (eloraSr != null)
            {
                if (Mathf.Abs(to.y) > Mathf.Abs(to.x) * 1.25f)
                {
                    eloraSr.sprite = to.y > 0f ? sprEloraBack : sprEloraFront;
                    eloraSr.flipX = false;
                }
                else
                {
                    eloraSr.sprite = sprEloraSide != null ? sprEloraSide : sprEloraFront;
                    eloraSr.flipX = to.x < 0f;
                }
            }
            yield return null;
        }

        if (eloraSr != null)
        {
            eloraSr.sprite = sprEloraFront;
            eloraSr.flipX = false;
        }
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(true);
    }

    private IEnumerator ShakeCameraRoutine(float mag, float dur)
    {
        if (mainCam == null) yield break;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            Vector3 basePos = mainCam.transform.position;
            mainCam.transform.position = basePos + new Vector3(Random.Range(-mag, mag), Random.Range(-mag, mag), 0f);
            yield return null;
        }
    }

    private IEnumerator FadeScreenRoutine(float fromA, float toA, float dur)
    {
        if (fadeOverlay == null) yield break;
        float t = 0f;
        Color c = fadeOverlay.color;
        while (t < dur)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(fromA, toA, Mathf.Clamp01(t / dur));
            fadeOverlay.color = c;
            yield return null;
        }
        c.a = toA;
        fadeOverlay.color = c;
    }

    public void SkipToStage1Prologue()
    {
        if (isCutscene && storyStep >= 4) return;
        StopAllCoroutines();
        StartCoroutine(SkipRoutine());
    }

    private IEnumerator SkipRoutine()
    {
        isCutscene = true;
        yield return FadeScreenRoutine(fadeOverlay != null ? fadeOverlay.color.a : 0f, 1f, 0.35f);
        LoadNextStage();
    }

    private void LoadNextStage()
    {
        string target = PlayerPrefs.GetString("TargetSceneName", "Stage1_Prologue");
        if (string.IsNullOrEmpty(target) || target == "Next" || target == "CharacterSelect")
            target = "Stage1_Prologue";

        PlayerPrefs.SetString("SelectedCharacterName", "Aether");
        PlayerPrefs.Save();
        SceneManager.LoadScene(target);
    }

    private Sprite CreateSolidSprite()
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var cols = new Color[16];
        for (int i = 0; i < 16; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
    }

    private Sprite GetRadialGlowSprite()
    {
        if (radialGlowSprite != null) return radialGlowSprite;
        const int sz = 48;
        var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        for (int x = 0; x < sz; x++)
        {
            float dx = (x - c) / c;
            float dy = (y - c) / c;
            float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
        }
        tex.Apply();
        radialGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
        return radialGlowSprite;
    }
}
