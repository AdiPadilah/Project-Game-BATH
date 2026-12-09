using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ChildhoodFlashbackController — Scene prolog yang bisa dimainkan sebagai Aether Kecil
/// di Pelataran Istana & Benteng Kerajaan Asteria (top-down 2.5D pixel-art).
/// Memakai aset kastil, lapangan latihan, patung, air mancur, dan tahta yang dislice manual.
/// </summary>
public class ChildhoodFlashbackController : MonoBehaviour
{
    private Camera mainCam;
    private Transform playerTr;
    private SpriteRenderer playerSr;
    private SpriteRenderer playerShadowSr;
    private Transform eloraTr;
    private SpriteRenderer eloraSr;
    private GameObject eloraPromptMarker;

    private Sprite sprAetherFront, sprAetherSide, sprAetherBack;
    private Sprite sprEloraFront, sprEloraSide, sprEloraBack;
    private Sprite radialGlowSprite;

    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private AudioClip bgmPalace;
    private AudioClip bgmDarkCollapse;

    private Canvas hudCanvas;
    private TMP_Text txtObjective;
    private TMP_Text txtHint;
    private Image fadeOverlay;
    private GameObject titleCardRoot;
    private TMP_Text txtTitleMain;
    private TMP_Text txtTitleSub;
    private SpriteRenderer worldSkyTintSr;
    private GameObject riftVortexRoot;
    private readonly List<Transform> riftSpins = new List<Transform>();
    private readonly List<Transform> petalTransforms = new List<Transform>();
    private readonly List<Vector3> petalBasePos = new List<Vector3>();
    private readonly List<SpriteRenderer> lampGlows = new List<SpriteRenderer>();

    private int storyStep = 0; // 0 = training yard & garden, 1 = royal fountain, 2 = throne & east arch collapse, 3 = done
    private bool isCutscene = false;
    private Vector2 lastFacing = Vector2.down;
    private float walkAnimPhase = 0f;
    private float moveSpeed = 4.2f;

    private readonly Vector2[] eloraSpots = new Vector2[]
    {
        new Vector2(-4.8f, -1.25f), // Spot 0: Lapangan Latihan & Taman Pagar Ungu
        new Vector2( 2.2f, -1.60f), // Spot 1: Pelataran Air Mancur & Patung Kerajaan
        new Vector2(11.4f, -0.95f)  // Spot 2: Ruang Tahta & Gerbang Timur
    };

    private const float MinX = -13.6f;
    private const float MaxX =  13.8f;
    private const float MinY = -3.6f;
    private const float MaxY =  0.40f;

    private void Start()
    {
        Time.timeScale = 1f;
        SetupCamera();
        LoadCharacterSprites();
        BuildPalaceWorld();
        BuildYoungAether();
        BuildYoungElora();
        BuildHUD();
        SetupAudio();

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
        mainCam.transform.position = new Vector3(-9.5f, 0.1f, -10f);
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
    // WORLD BUILDER (Top-Down 2.5D Pixel-Art Pelataran & Kastil Asteria)
    // =========================================================================
    private void BuildPalaceWorld()
    {
        var worldRoot = new GameObject("AsteriaPalace_World").transform;

        // 1. Latar Langit Malam Senja Kerajaan (Indigo-Violet Hangat)
        var skyGo = new GameObject("SkyBackdrop");
        skyGo.transform.SetParent(worldRoot, false);
        skyGo.transform.position = new Vector3(0f, 1.5f, 5f);
        skyGo.transform.localScale = new Vector3(52f, 26f, 1f);
        worldSkyTintSr = skyGo.AddComponent<SpriteRenderer>();
        worldSkyTintSr.sprite = CreateSolidSprite();
        worldSkyTintSr.color = new Color(0.11f, 0.08f, 0.22f, 1f);
        worldSkyTintSr.sortingOrder = -500;

        // 2. Ubin Pelataran Batu & Marmer Istana (Seamless Top-Down Tile Grid)
        Sprite tileCobble  = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_path");
        Sprite tileDark    = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_dark");
        Sprite tileMarble  = Resources.Load<Sprite>("Story/Childhood/Env/tile_marble_check");
        Sprite tileCrest   = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_ornate");
        Sprite tileCrestAu = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_gold");
        Sprite tileCross   = Resources.Load<Sprite>("Story/Childhood/Env/tile_crossroad");

        const float tileStepX = 2.04f;
        const float tileStepY = 1.68f;
        for (int ix = -8; ix <= 8; ix++)
        {
            float gx = ix * tileStepX;
            for (int iy = -3; iy <= 1; iy++)
            {
                float gy = iy * tileStepY - 0.15f;
                Sprite chosen = tileCobble;
                float scale = 2.15f;

                if (ix >= -1 && ix <= 3 && iy >= -2 && iy <= 0)
                    chosen = tileMarble ?? tileCobble;
                else if (ix >= 4)
                    chosen = tileDark ?? tileCobble;

                if (ix == 1 && iy == -1 && tileCrest != null)
                    chosen = tileCrest;
                else if (ix == 6 && iy == -1 && tileCrestAu != null)
                    chosen = tileCrestAu;
                else if (ix == -3 && iy == -1 && tileCross != null)
                    chosen = tileCross;

                if (chosen == null) continue;

                var tGo = new GameObject("FloorTile");
                tGo.transform.SetParent(worldRoot, false);
                tGo.transform.position = new Vector3(gx, gy, 0f);
                tGo.transform.localScale = new Vector3(scale, scale, 1f);
                var tsr = tGo.AddComponent<SpriteRenderer>();
                tsr.sprite = chosen;
                tsr.color = new Color(0.95f, 0.93f, 1f, 1f);
                tsr.sortingOrder = -420;
            }
        }

        // Karpet Kerajaan Ungu memanjang di jalur utama
        Sprite carpetRunner = Resources.Load<Sprite>("Story/Childhood/Env/carpet_runner_purple");
        Sprite carpetBlock  = Resources.Load<Sprite>("Story/Childhood/Env/carpet_purple");
        if (carpetRunner != null)
        {
            for (float cx = -11.5f; cx <= 11.5f; cx += 2.25f)
            {
                var cGo = new GameObject("RoyalCarpetRunner");
                cGo.transform.SetParent(worldRoot, false);
                cGo.transform.position = new Vector3(cx, -1.65f, 0f);
                cGo.transform.localScale = new Vector3(2.35f, 2.35f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpetRunner;
                csr.sortingOrder = -360;
            }
        }
        if (carpetBlock != null)
        {
            var cbGo = new GameObject("RoyalCarpetDais");
            cbGo.transform.SetParent(worldRoot, false);
            cbGo.transform.position = new Vector3(2.2f, -0.35f, 0f);
            cbGo.transform.localScale = new Vector3(2.2f, 2.2f, 1f);
            var cbsr = cbGo.AddComponent<SpriteRenderer>();
            cbsr.sprite = carpetBlock;
            cbsr.sortingOrder = -355;
        }

        // 3. Parit Air & Jembatan Masuk Barat
        SpawnEnvProp(worldRoot, "Moat_N", "Story/Childhood/Env/water_moat", new Vector2(-15.5f, 0.65f), 2.35f, -430, false);
        SpawnEnvProp(worldRoot, "Moat_S", "Story/Childhood/Env/water_moat", new Vector2(-15.5f, -3.1f), 2.35f, -430, false);
        SpawnEnvProp(worldRoot, "West_Drawbridge", "Story/Childhood/Env/drawbridge", new Vector2(-14.8f, -1.45f), 2.15f, -350, false);
        SpawnEnvProp(worldRoot, "West_Bridge", "Story/Childhood/Env/bridge_stone", new Vector2(-15.0f, 1.35f), 1.95f, -350, false);

        // 4. Dinding Benteng, Gerbang Kastil & Menara Utara (Latar Belakang Megah)
        SpawnEnvProp(worldRoot, "Wall_North_West", "Story/Childhood/Env/fortress_wall_gargoyle", new Vector2(-8.6f, 2.55f), 2.35f, -260, false);
        SpawnEnvProp(worldRoot, "Tower_NW", "Story/Childhood/Env/tower_purple_1", new Vector2(-12.6f, 3.05f), 2.45f, -245, false);
        SpawnEnvProp(worldRoot, "Castle_MainGate", "Story/Childhood/Env/castle_keep_gate", new Vector2(2.2f, 2.85f), 2.55f, -250, false);
        SpawnEnvProp(worldRoot, "Tower_MidL", "Story/Childhood/Env/tower_purple_2", new Vector2(-2.2f, 3.15f), 2.35f, -248, false);
        SpawnEnvProp(worldRoot, "Tower_MidR", "Story/Childhood/Env/tower_purple_1", new Vector2(6.5f, 3.15f), 2.40f, -248, false);
        SpawnEnvProp(worldRoot, "Wall_North_East", "Story/Childhood/Env/castle_gatehouse", new Vector2(10.8f, 2.55f), 2.35f, -260, false);

        // Kaca Patri, Panji & Bendera Kerajaan di Dinding Utara
        SpawnEnvProp(worldRoot, "Banner_N1", "Story/Childhood/Env/banner_royal_crest", new Vector2(-5.5f, 2.15f), 1.75f, -230, false);
        SpawnEnvProp(worldRoot, "Banner_N2", "Story/Childhood/Env/banner_fleur_1", new Vector2(-0.8f, 1.95f), 1.75f, -230, false);
        SpawnEnvProp(worldRoot, "Banner_N3", "Story/Childhood/Env/banner_fleur_2", new Vector2( 5.1f, 1.95f), 1.75f, -230, false);
        SpawnEnvProp(worldRoot, "Flag_West", "Story/Childhood/Env/flag_royal_1", new Vector2(-11.4f, 2.35f), 1.85f, -230, false);
        SpawnEnvProp(worldRoot, "Flag_East", "Story/Childhood/Env/flag_royal_2", new Vector2(13.6f, 2.35f), 1.85f, -230, false);

        // Pagar Besi & Balustrade Selatan (Batas Depan Pelataran)
        SpawnEnvProp(worldRoot, "Gate_South_Main", "Story/Childhood/Env/gate_ornate_lamps", new Vector2(2.2f, -4.05f), 2.2f, 180, false);
        SpawnEnvProp(worldRoot, "Fence_SW1", "Story/Childhood/Env/fence_iron", new Vector2(-3.2f, -4.15f), 2.1f, 180, false);
        SpawnEnvProp(worldRoot, "Fence_SW2", "Story/Childhood/Env/fence_iron", new Vector2(-8.0f, -4.15f), 2.1f, 180, false);
        SpawnEnvProp(worldRoot, "Balustrade_SE1", "Story/Childhood/Env/balustrade_fl_1", new Vector2(6.5f, -4.15f), 2.0f, 180, false);
        SpawnEnvProp(worldRoot, "Balustrade_SE2", "Story/Childhood/Env/balustrade_fl_2", new Vector2(9.6f, -4.15f), 2.0f, 180, false);

        // 5. ZONA A (Barat): Lapangan Latihan & Taman Pagar Ungu
        //    Tempat Spot 0 (Sparring Pedang Kayu bersama Elora!)
        SpawnEnvProp(worldRoot, "RoyalCarriage", "Story/Childhood/Env/carriage_royal", new Vector2(-11.8f, 0.35f), 2.05f, 0, true, -0.55f);
        SpawnEnvProp(worldRoot, "NoticeBoard", "Story/Childhood/Env/notice_board", new Vector2(-12.2f, -2.95f), 1.85f, 0, true, -0.45f);
        SpawnEnvProp(worldRoot, "GardenGazebo", "Story/Childhood/Env/gazebo_stone", new Vector2(-9.6f, 0.95f), 2.10f, 0, true, -0.95f);

        // Pagar Tanaman Ungu & Bunga
        SpawnEnvProp(worldRoot, "Hedge_TL", "Story/Childhood/Env/hedge_tl", new Vector2(-10.8f, -2.5f), 1.9f, 0, true, -0.4f);
        SpawnEnvProp(worldRoot, "Hedge_BR", "Story/Childhood/Env/hedge_br", new Vector2(-8.6f, -3.1f), 1.9f, 0, true, -0.4f);
        SpawnEnvProp(worldRoot, "Topiary_Lion", "Story/Childhood/Env/topiary_lion", new Vector2(-7.8f, 0.75f), 1.85f, 0, true, -0.4f);
        SpawnEnvProp(worldRoot, "FlowerBed_W1", "Story/Childhood/Env/flower_bed_long", new Vector2(-5.2f, 1.25f), 1.95f, 0, true, -0.35f);
        SpawnEnvProp(worldRoot, "FlowerBed_W2", "Story/Childhood/Env/flower_bed_sm_1", new Vector2(-7.2f, -3.25f), 1.85f, 0, true, -0.3f);

        // Tenda Kerajaan, Boneka Latihan, Rak Pedang & Target Panah (Spot 0)
        SpawnEnvProp(worldRoot, "RoyalTent", "Story/Childhood/Env/tent_royal", new Vector2(-4.4f, 0.70f), 2.15f, 0, true, -0.75f);
        SpawnEnvProp(worldRoot, "Dummy_1", "Story/Childhood/Env/dummy_1", new Vector2(-6.2f, -0.55f), 1.80f, 0, true, -0.45f);
        SpawnEnvProp(worldRoot, "Dummy_2", "Story/Childhood/Env/dummy_2", new Vector2(-5.3f, -0.45f), 1.80f, 0, true, -0.50f);
        SpawnEnvProp(worldRoot, "Target_1", "Story/Childhood/Env/target_1", new Vector2(-3.1f, 0.65f), 1.80f, 0, true, -0.40f);
        SpawnEnvProp(worldRoot, "Rack_Swords", "Story/Childhood/Env/rack_swords", new Vector2(-3.3f, -0.30f), 1.80f, 0, true, -0.35f);
        SpawnEnvProp(worldRoot, "Rack_Spears", "Story/Childhood/Env/rack_spears", new Vector2(-2.2f, 0.50f), 1.80f, 0, true, -0.45f);
        SpawnEnvProp(worldRoot, "Barrels_W", "Story/Childhood/Env/barrels", new Vector2(-2.7f, -3.15f), 1.75f, 0, true, -0.3f);
        SpawnLampWithHalo(worldRoot, "Lamp_W", "Story/Childhood/Env/lamp_double", new Vector2(-7.3f, 0.25f), 1.95f);

        // 6. ZONA B (Tengah): Air Mancur Ungu Bercahaya & Patung Penjaga Kerajaan (Spot 1)
        SpawnEnvProp(worldRoot, "RoyalFountain", "Story/Childhood/Env/fountain_purple", new Vector2(2.2f, 0.05f), 2.35f, 0, true, -0.85f);
        SpawnEnvProp(worldRoot, "Statue_King", "Story/Childhood/Env/statue_king", new Vector2(-0.55f, 0.85f), 2.05f, 0, true, -0.85f);
        SpawnEnvProp(worldRoot, "Statue_Knight", "Story/Childhood/Env/statue_knight", new Vector2(4.95f, 0.85f), 2.05f, 0, true, -0.85f);
        SpawnEnvProp(worldRoot, "Statue_Griffin", "Story/Childhood/Env/statue_griffin", new Vector2(-0.55f, -2.85f), 1.95f, 0, true, -0.75f);
        SpawnEnvProp(worldRoot, "Statue_Lion", "Story/Childhood/Env/statue_lion", new Vector2(4.95f, -2.95f), 1.95f, 0, true, -0.55f);
        SpawnEnvProp(worldRoot, "Bench_MidL", "Story/Childhood/Env/bench_stone", new Vector2(0.85f, -2.95f), 1.85f, 0, true, -0.3f);
        SpawnEnvProp(worldRoot, "Bench_MidR", "Story/Childhood/Env/bench_stone", new Vector2(3.55f, -2.95f), 1.85f, 0, true, -0.3f);
        SpawnEnvProp(worldRoot, "Well_Stone", "Story/Childhood/Env/well_stone", new Vector2(6.55f, -2.85f), 1.85f, 0, true, -0.55f);
        SpawnLampWithHalo(worldRoot, "Lamp_MidL", "Story/Childhood/Env/lamp_single", new Vector2(0.45f, 0.65f), 1.95f);
        SpawnLampWithHalo(worldRoot, "Lamp_MidR", "Story/Childhood/Env/lamp_single", new Vector2(3.95f, 0.65f), 1.95f);

        // 7. ZONA C (Timur): Tangga Kerajaan, Ruang Tahta & Gerbang Timur (Spot 2)
        SpawnEnvProp(worldRoot, "GrandStair_East", "Story/Childhood/Env/grand_stair_purple", new Vector2(8.5f, 1.05f), 2.15f, 0, true, -0.95f);
        SpawnEnvProp(worldRoot, "Pillar_E1", "Story/Childhood/Env/pillar_gold_1", new Vector2(9.7f, -0.15f), 1.95f, 0, true, -0.95f);
        SpawnEnvProp(worldRoot, "Pillar_E2", "Story/Childhood/Env/pillar_gold_2", new Vector2(13.1f, -0.15f), 1.95f, 0, true, -0.95f);
        SpawnEnvProp(worldRoot, "Throne_Dais", "Story/Childhood/Env/throne_royal", new Vector2(11.4f, 0.95f), 2.15f, 0, true, -0.85f);
        SpawnEnvProp(worldRoot, "Armor_Guard_L", "Story/Childhood/Env/armor_guard_1", new Vector2(10.25f, 0.55f), 1.85f, 0, true, -0.55f);
        SpawnEnvProp(worldRoot, "Armor_Guard_R", "Story/Childhood/Env/armor_guard_2", new Vector2(12.55f, 0.55f), 1.85f, 0, true, -0.55f);
        SpawnEnvProp(worldRoot, "Brazier_E1", "Story/Childhood/Env/brazier_purple_1", new Vector2(9.9f, -2.55f), 1.90f, 0, true, -0.35f);
        SpawnEnvProp(worldRoot, "Brazier_E2", "Story/Childhood/Env/brazier_purple_2", new Vector2(12.9f, -2.55f), 1.90f, 0, true, -0.35f);
        Transform eastArch = SpawnEnvProp(worldRoot, "East_Gate_Arch", "Story/Childhood/Env/gate_iron_curved", new Vector2(13.8f, 0.10f), 2.05f, 0, true, -0.55f);

        // 8. Rift Kehancuran Tersembunyi di Ruang Tahta / Gerbang Timur (muncul saat klimaks)
        riftVortexRoot = new GameObject("EastArch_CataclysmRift");
        riftVortexRoot.transform.SetParent(worldRoot, false);
        Vector3 riftPos = eastArch != null ? new Vector3(11.4f, 1.35f, 0f) : new Vector3(11.4f, 1.35f, 0f);
        riftVortexRoot.transform.position = riftPos;

        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var rGo = new GameObject("RiftCircle");
            rGo.transform.SetParent(riftVortexRoot.transform, false);
            rGo.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            var sr = rGo.AddComponent<SpriteRenderer>();
            sr.sprite = runicSpr;
            sr.color = new Color(0.95f, 0.30f, 0.75f, 0.88f);
            sr.sortingOrder = 50;
            riftSpins.Add(rGo.transform);
        }
        if (vortexSpr != null)
        {
            var vGo = new GameObject("RiftSwirl");
            vGo.transform.SetParent(riftVortexRoot.transform, false);
            vGo.transform.localScale = new Vector3(1.25f, 1.45f, 1f);
            var sr = vGo.AddComponent<SpriteRenderer>();
            sr.sprite = vortexSpr;
            sr.color = new Color(0.88f, 0.25f, 1f, 0.94f);
            sr.sortingOrder = 51;
            riftSpins.Add(vGo.transform);
        }
        riftVortexRoot.SetActive(false);

        // 9. Partikel Cahaya Ungu Hangat di Pelataran Istana
        Sprite glowSpr = GetRadialGlowSprite();
        for (int i = 0; i < 24; i++)
        {
            var pGo = new GameObject("PalaceMote_" + i);
            pGo.transform.SetParent(worldRoot, false);
            Vector3 pPos = new Vector3(Random.Range(-13.5f, 13.5f), Random.Range(-3.2f, 2.5f), 0f);
            pGo.transform.position = pPos;
            float sz = Random.Range(0.14f, 0.28f);
            pGo.transform.localScale = new Vector3(sz, sz, 1f);
            var psr = pGo.AddComponent<SpriteRenderer>();
            psr.sprite = glowSpr;
            psr.color = new Color(0.88f, 0.65f, 1f, Random.Range(0.45f, 0.85f));
            psr.sortingOrder = 120;
            petalTransforms.Add(pGo.transform);
            petalBasePos.Add(pPos);
        }
    }

    private void SpawnLampWithHalo(Transform parent, string name, string path, Vector2 pos, float scale)
    {
        Transform tr = SpawnEnvProp(parent, name, path, pos, scale, 0, true, -0.75f);
        if (tr == null) return;

        var halo = new GameObject("LampHalo");
        halo.transform.SetParent(tr, false);
        halo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        halo.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
        var hsr = halo.AddComponent<SpriteRenderer>();
        hsr.sprite = GetRadialGlowSprite();
        hsr.color = new Color(0.75f, 0.35f, 1f, 0.38f);
        hsr.sortingOrder = -220;
        lampGlows.Add(hsr);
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
        playerTr.position = new Vector3(-11.2f, -1.75f, 0f);
        playerTr.localScale = new Vector3(0.88f, 0.88f, 1f);

        playerSr = go.AddComponent<SpriteRenderer>();
        playerSr.sprite = sprAetherFront;

        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.95f, 5, true);

        var sh = new GameObject("Shadow");
        sh.transform.SetParent(playerTr, false);
        sh.transform.localPosition = new Vector3(0f, -0.98f, 0f);
        sh.transform.localScale = new Vector3(1.1f, 0.34f, 1f);
        playerShadowSr = sh.AddComponent<SpriteRenderer>();
        playerShadowSr.sprite = GetRadialGlowSprite();
        playerShadowSr.color = new Color(0.05f, 0.02f, 0.12f, 0.65f);
        playerShadowSr.sortingOrder = -290;
    }

    private void BuildYoungElora()
    {
        var go = new GameObject("YoungElora");
        eloraTr = go.transform;
        eloraTr.position = new Vector3(eloraSpots[0].x, eloraSpots[0].y, 0f);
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
        var mr = eloraPromptMarker.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 200;
    }

    // =========================================================================
    // HUD (Objective Banner + Skip + Title Card)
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

        var objGo = new GameObject("ObjBanner", typeof(RectTransform), typeof(Image));
        objGo.transform.SetParent(hudCanvas.transform, false);
        var ort = objGo.GetComponent<RectTransform>();
        ort.anchorMin = new Vector2(0.5f, 1f);
        ort.anchorMax = new Vector2(0.5f, 1f);
        ort.pivot = new Vector2(0.5f, 1f);
        ort.anchoredPosition = new Vector2(0f, -18f);
        ort.sizeDelta = new Vector2(680f, 44f);
        objGo.GetComponent<Image>().color = new Color(0.08f, 0.04f, 0.16f, 0.86f);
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
        txtObjective.text = "PROLOG MASA KECIL  •  Benteng Kerajaan Asteria (Sebelum Kehancuran)";

        var hintGo = new GameObject("HintBox", typeof(RectTransform), typeof(Image));
        hintGo.transform.SetParent(hudCanvas.transform, false);
        var hrt = hintGo.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(0f, 1f);
        hrt.pivot = new Vector2(0f, 1f);
        hrt.anchoredPosition = new Vector2(22f, -18f);
        hrt.sizeDelta = new Vector2(360f, 38f);
        hintGo.GetComponent<Image>().color = new Color(0.07f, 0.04f, 0.15f, 0.78f);

        var htGo = new GameObject("TxtHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        htGo.transform.SetParent(hintGo.transform, false);
        var htrt = htGo.GetComponent<RectTransform>();
        htrt.anchorMin = Vector2.zero;
        htrt.anchorMax = Vector2.one;
        htrt.offsetMin = new Vector2(12f, 2f);
        htrt.offsetMax = new Vector2(-12f, -2f);
        txtHint = htGo.GetComponent<TextMeshProUGUI>();
        if (tmpFont != null) txtHint.font = tmpFont;
        txtHint.fontSize = 13.5f;
        txtHint.fontStyle = FontStyles.Bold;
        txtHint.alignment = TextAlignmentOptions.Center;
        txtHint.color = new Color(1f, 0.88f, 0.55f, 1f);
        txtHint.text = "Gerak: WASD / Panah  •  Hampiri Elora";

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
    // GAMEPLAY & STORY SEQUENCES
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
                "Dahulu kala, sebelum dunia retak menjadi abu dan bayangan... benteng Istana Asteria masih dipenuhi lentera ungu dan tawa keluarga kerajaan.",
                null,
                "Kerajaan Asteria  •  Sepuluh Tahun Lalu",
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

        txtObjective.text = "Kenangan 1 / 3  •  Temui Elora di Lapangan Latihan & Tenda Kerajaan";
        isCutscene = false;
    }

    private void Update()
    {
        float t = Time.time;

        for (int i = 0; i < petalTransforms.Count; i++)
        {
            var pt = petalTransforms[i];
            if (pt == null) continue;
            Vector3 b = petalBasePos[i];
            pt.position = b + new Vector3(
                Mathf.Sin(t * 0.7f + i * 0.8f) * 0.65f,
                Mathf.Cos(t * 0.55f + i * 1.1f) * 0.38f,
                0f);
        }

        for (int i = 0; i < lampGlows.Count; i++)
        {
            var g = lampGlows[i];
            if (g == null) continue;
            Color c = g.color;
            c.a = 0.28f + 0.14f * Mathf.Sin(t * 3.1f + i * 1.4f);
            g.color = c;
        }

        for (int i = 0; i < riftSpins.Count; i++)
        {
            if (riftSpins[i] != null)
                riftSpins[i].Rotate(0f, 0f, (i % 2 == 0 ? 95f : -160f) * Time.deltaTime);
        }

        if (eloraPromptMarker != null)
        {
            eloraPromptMarker.transform.localPosition = new Vector3(0f, 1.52f + Mathf.Sin(t * 3.8f) * 0.08f, 0f);
        }

        if (Input.GetKeyDown(KeyCode.Escape) && !isCutscene)
        {
            SkipToStage1Prologue();
            return;
        }

        UpdateCameraFollow();

        if (isCutscene || playerTr == null) return;

        HandleMovement();
        CheckStoryTriggers();
    }

    private void HandleMovement()
    {
        float h = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                - (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A) ? 1f : 0f);
        float v = (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W) ? 1f : 0f)
                - (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S) ? 1f : 0f);

        Vector2 dir = new Vector2(h, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();

        Vector3 nextPos = playerTr.position + new Vector3(dir.x, dir.y, 0f) * moveSpeed * Time.deltaTime;
        nextPos.x = Mathf.Clamp(nextPos.x, MinX, MaxX);
        nextPos.y = Mathf.Clamp(nextPos.y, MinY, MaxY);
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
        float tx = Mathf.Clamp(playerTr.position.x + 1.2f, -6.2f, 7.6f);
        float ty = Mathf.Clamp(playerTr.position.y + 0.85f, -0.45f, 1.35f);
        mainCam.transform.position = Vector3.Lerp(
            mainCam.transform.position,
            new Vector3(tx, ty, -10f),
            Time.deltaTime * 5.2f);
    }

    private void CheckStoryTriggers()
    {
        if (eloraTr == null || storyStep >= 3) return;
        float dist = Vector2.Distance(playerTr.position, eloraTr.position);
        if (dist > 1.80f) return;

        if (storyStep == 0)
            StartCoroutine(MemoryBeat1TrainingYardRoutine());
        else if (storyStep == 1)
            StartCoroutine(MemoryBeat2FountainRoutine());
        else if (storyStep == 2)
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
                "Kak Aether! Tenda sama boneka latihannya udah siap nih—katanya ksatria istana paling hebat juga mulai dari pedang kayu. Ayo tanding lagi!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Lapangan Latihan Istana",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_sparring",
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Ksatria sejati itu bukan yang pedangnya paling tajam, Elora. Tapi yang tahu siapa yang harus dijaga meski tangannya cuma memegang kayu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "Lapangan Latihan Istana",
                new Color(0.45f, 0.35f, 0.88f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_sparring",
                voicePitch: 1.15f),
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Hmph, Kakak pintar banget memutar kata... Tapi lihat deh—pedang kayu ini nggak seberat wajah serius Kakak barusan!",
                "Story/Childhood/Chars/elora_kid_expr_shy",
                "Lapangan Latihan Istana",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.25f)
        });

        yield return MoveEloraTo(eloraSpots[1], 4.2f);
        txtObjective.text = "Kenangan 2 / 3  •  Temui Elora di Air Mancur Patung Kerajaan";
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
                "Kak... kalau suatu hari langit benteng ini berubah gelap dan semua lentera padam, kakak nggak bakal ninggalin aku sendirian, kan?",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Pelataran Air Mancur",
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
                "Hehe... berarti selama aku masih bisa lihat Kak Aether, malamnya nggak pernah benar-benar gelap!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Janji Di Bawah Langit Senja",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_headpat",
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Janji. Takkan ada akhir yang boleh menyentuhmu sebelum aku berdiri di depanmu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "",
                new Color(0.45f, 0.35f, 0.88f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.12f)
        });

        yield return MoveEloraTo(eloraSpots[2], 4.5f);
        txtObjective.text = "Kenangan 3 / 3  •  Ikuti Elora ke Tangga & Tahta Timur";
        isCutscene = false;
    }

    private IEnumerator MemoryBeat3ThroneCollapseRoutine()
    {
        isCutscene = true;
        storyStep = 3;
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
        if (worldSkyTintSr != null) worldSkyTintSr.color = new Color(0.05f, 0.01f, 0.10f, 1f);
        StartCoroutine(ShakeCameraRoutine(0.22f, 0.55f));

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Kak Aether...! Langit ruang tahta terbelah! Kenapa seluruh cahaya Istana Asteria tersedot ke pusaran itu?!",
                "Story/Childhood/Chars/elora_kid_expr_shock",
                "Malam Kehancuran Asteria",
                new Color(0.95f, 0.28f, 0.42f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Lari ke belakangku, Elora! Pegang tanganku—JANGAN LEPASKAN!",
                "Story/Childhood/Chars/aether_kid_expr_angry",
                "Malam Kehancuran Asteria",
                new Color(0.85f, 0.25f, 0.45f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.18f),
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Maaf, Kak... Ternyata yang padam duluan bukan lenteranya, tapi waktuku. Kalau suatu hari kakak bangun di dunia yang sudah hancur... <color=#E2B8FF>jangan ikut berhenti bersama masa lalu, ya?</color>",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Kata Terakhir Di Depan Tahta",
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
                "Benteng tempat kita tertawa dulu kini tinggal kuburan batu dan bayangan. Tapi selama aku masih hidup... aku akan menjemput kembali gema yang tertinggal.",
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
                eloraSr.sprite = sprEloraSide != null ? sprEloraSide : sprEloraFront;
                eloraSr.flipX = to.x < 0f;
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
        if (isCutscene && storyStep >= 3) return;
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
