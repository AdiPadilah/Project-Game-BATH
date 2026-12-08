using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ChildhoodFlashbackController — Scene prolog yang bisa dimainkan sebagai Aether Kecil
/// di halaman Istana Asteria sebelum dunia runtuh (Before The End).
/// Memakai aset kastil putih-ungu & sprite Aether Kecil + Elora yang dislice manual.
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

    private int storyStep = 0; // 0 = talk at garden, 1 = talk at fountain, 2 = eastern arch collapse, 3 = done
    private bool isCutscene = false;
    private Vector2 lastFacing = Vector2.down;
    private float walkAnimPhase = 0f;
    private float moveSpeed = 4.2f;

    private readonly Vector2[] eloraSpots = new Vector2[]
    {
        new Vector2(-4.4f, -1.15f), // Spot 0: Taman Blossom & Gazebo
        new Vector2( 2.8f, -1.45f), // Spot 1: Air Mancur & Patung Malaikat
        new Vector2(11.4f, -0.95f)  // Spot 2: Jembatan & Gerbang Timur
    };

    private const float MinX = -13.5f;
    private const float MaxX =  14.2f;
    private const float MinY = -3.8f;
    private const float MaxY =  0.45f;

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
        mainCam.backgroundColor = new Color(0.15f, 0.10f, 0.28f, 1f);
        mainCam.transform.position = new Vector3(-9.5f, 0.2f, -10f);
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
    // WORLD BUILDER (Kastil Asteria Putih-Ungu dari Aset Slice Manual)
    // =========================================================================
    private void BuildPalaceWorld()
    {
        var worldRoot = new GameObject("AsteriaPalace_World").transform;

        // 1. Latar Langit Senja Hangat Ungu-Emas
        var skyGo = new GameObject("SkyBackdrop");
        skyGo.transform.SetParent(worldRoot, false);
        skyGo.transform.position = new Vector3(0f, 2f, 5f);
        skyGo.transform.localScale = new Vector3(50f, 25f, 1f);
        worldSkyTintSr = skyGo.AddComponent<SpriteRenderer>();
        worldSkyTintSr.sprite = CreateSolidSprite();
        worldSkyTintSr.color = new Color(0.19f, 0.13f, 0.34f, 1f);
        worldSkyTintSr.sortingOrder = -500;

        // Sunset glow halo behind castle
        var sunSpr = Resources.Load<Sprite>("UI/fire_glow");
        if (sunSpr != null)
        {
            var glowGo = new GameObject("PalaceHorizonGlow");
            glowGo.transform.SetParent(worldRoot, false);
            glowGo.transform.position = new Vector3(-2.5f, 3.2f, 2f);
            glowGo.transform.localScale = new Vector3(5.2f, 3.8f, 1f);
            var gsr = glowGo.AddComponent<SpriteRenderer>();
            gsr.sprite = sunSpr;
            gsr.color = new Color(0.95f, 0.68f, 1f, 0.28f);
            gsr.sortingOrder = -450;
        }

        // 2. Pelataran Batu Istana (Tiled stone tiles + Royal Violet Carpet)
        Sprite tile1 = Resources.Load<Sprite>("Story/Childhood/Env/tile_stone_1");
        Sprite tile2 = Resources.Load<Sprite>("Story/Childhood/Env/tile_stone_2");
        Sprite carpet = Resources.Load<Sprite>("Story/Childhood/Env/carpet_royal");

        for (float gx = -16f; gx <= 17f; gx += 1.95f)
        {
            for (float gy = -4.2f; gy <= 0.8f; gy += 1.25f)
            {
                Sprite tileSpr = (((int)(gx + gy)) % 2 == 0) ? tile1 : tile2;
                if (tileSpr == null) tileSpr = tile1 ?? tile2;
                if (tileSpr == null) continue;

                var tGo = new GameObject("StoneTile");
                tGo.transform.SetParent(worldRoot, false);
                tGo.transform.position = new Vector3(gx, gy, 0f);
                tGo.transform.localScale = new Vector3(3.15f, 3.15f, 1f);
                var tsr = tGo.AddComponent<SpriteRenderer>();
                tsr.sprite = tileSpr;
                tsr.color = new Color(0.92f, 0.88f, 0.98f, 1f);
                tsr.sortingOrder = -400;
            }
        }

        if (carpet != null)
        {
            for (float cx = -11.5f; cx <= 13.5f; cx += 3.55f)
            {
                var cGo = new GameObject("RoyalCarpet");
                cGo.transform.SetParent(worldRoot, false);
                cGo.transform.position = new Vector3(cx, -1.65f, 0f);
                cGo.transform.localScale = new Vector3(3.0f, 2.2f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpet;
                csr.sortingOrder = -350;
            }
        }

        // 3. Latar Kastil Megah & Tembok Pagar Utara
        SpawnEnvProp(worldRoot, "RoyalCastle_Main", "Story/Childhood/Env/castle_royal", new Vector2(-1.0f, 4.35f), 2.15f, -320, false);
        SpawnEnvProp(worldRoot, "RoyalWall_West", "Story/Childhood/Env/wall_and_gate", new Vector2(-8.8f, 1.35f), 2.15f, -260, false);
        SpawnEnvProp(worldRoot, "RoyalWall_East", "Story/Childhood/Env/wall_and_gate", new Vector2( 6.8f, 1.35f), 2.15f, -260, false);

        SpawnEnvProp(worldRoot, "Banner_1", "Story/Childhood/Env/banner_tall_1", new Vector2(-12.0f, 2.35f), 1.65f, -240, false);
        SpawnEnvProp(worldRoot, "Banner_2", "Story/Childhood/Env/banner_tall_2", new Vector2(  6.2f, 2.35f), 1.65f, -240, false);
        SpawnEnvProp(worldRoot, "Flag_Royal", "Story/Childhood/Env/flag_royal", new Vector2(13.2f, 2.55f), 1.65f, -240, false);

        // 4. Zona A (Kiri): Gazebo & Pohon Bunga Ungu
        SpawnEnvProp(worldRoot, "Gazebo_West", "Story/Childhood/Env/gazebo_royal", new Vector2(-9.8f, 1.65f), 1.65f, 0, true, -1.75f);
        SpawnEnvProp(worldRoot, "Trees_West", "Story/Childhood/Env/trees_blossom", new Vector2(-13.0f, 0.55f), 1.80f, 0, true, -1.25f);
        SpawnEnvProp(worldRoot, "Tree_Garden", "Story/Childhood/Env/tree_blossom_single", new Vector2(-5.4f, 0.65f), 1.95f, 0, true, -1.25f);
        SpawnEnvProp(worldRoot, "Bush_1", "Story/Childhood/Env/bush_flower_1", new Vector2(-7.2f, -3.5f), 1.8f, 0, true, -0.3f);
        SpawnEnvProp(worldRoot, "Bush_2", "Story/Childhood/Env/bush_flower_2", new Vector2(-2.8f, -3.6f), 1.8f, 0, true, -0.3f);
        SpawnEnvProp(worldRoot, "Lamp_W", "Story/Childhood/Env/lamp_post_royal", new Vector2(-6.7f, 0.45f), 1.65f, 0, true, -1.1f);

        // 5. Zona B (Tengah): Patung Malaikat & Air Mancur Bercahaya
        SpawnEnvProp(worldRoot, "AngelStatue", "Story/Childhood/Env/statue_angel", new Vector2(0.0f, 0.85f), 1.75f, 0, true, -1.35f);
        SpawnEnvProp(worldRoot, "Fountain_Center", "Story/Childhood/Env/fountain_glow", new Vector2(2.8f, 0.40f), 1.95f, 0, true, -1.0f);
        SpawnEnvProp(worldRoot, "Urn_L", "Story/Childhood/Env/urn_flower", new Vector2(-1.4f, -0.25f), 1.65f, 0, true, -0.55f);
        SpawnEnvProp(worldRoot, "Urn_R", "Story/Childhood/Env/urn_flower", new Vector2( 5.0f, -0.25f), 1.65f, 0, true, -0.55f);
        SpawnEnvProp(worldRoot, "Lamp_C", "Story/Childhood/Env/lamp_post_royal", new Vector2(5.6f, 0.45f), 1.65f, 0, true, -1.1f);
        SpawnEnvProp(worldRoot, "Bush_3", "Story/Childhood/Env/bush_flower_3", new Vector2(2.9f, -3.7f), 1.8f, 0, true, -0.3f);

        // 6. Zona C (Kanan): Tangga Jembatan, Gerbang Lengkungan Timur & Reruntuhan Berlumut
        SpawnEnvProp(worldRoot, "Tree_East", "Story/Childhood/Env/tree_blossom_single", new Vector2(7.6f, 0.70f), 1.90f, 0, true, -1.25f);
        SpawnEnvProp(worldRoot, "GrandBridge", "Story/Childhood/Env/grand_stair_bridge", new Vector2(10.6f, 1.35f), 1.65f, -200, false);
        Transform archTr = SpawnEnvProp(worldRoot, "EastArch", "Story/Childhood/Env/arch_ornate", new Vector2(13.2f, 0.65f), 1.75f, 0, true, -1.25f);
        SpawnEnvProp(worldRoot, "Rocks_East", "Story/Childhood/Env/rocks_flowers", new Vector2(13.8f, -3.35f), 1.75f, 0, true, -0.4f);

        // 7. Rift Kegelapan Tersembunyi di Gerbang Timur (muncul saat klimaks kehancuran)
        riftVortexRoot = new GameObject("EastArch_CataclysmRift");
        riftVortexRoot.transform.SetParent(worldRoot, false);
        Vector3 riftPos = archTr != null ? archTr.position + new Vector3(0f, 0.25f, 0f) : new Vector3(13.2f, 0.9f, 0f);
        riftVortexRoot.transform.position = riftPos;

        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var rGo = new GameObject("RiftCircle");
            rGo.transform.SetParent(riftVortexRoot.transform, false);
            rGo.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            var sr = rGo.AddComponent<SpriteRenderer>();
            sr.sprite = runicSpr;
            sr.color = new Color(0.95f, 0.30f, 0.75f, 0.85f);
            sr.sortingOrder = 50;
            riftSpins.Add(rGo.transform);
        }
        if (vortexSpr != null)
        {
            var vGo = new GameObject("RiftSwirl");
            vGo.transform.SetParent(riftVortexRoot.transform, false);
            vGo.transform.localScale = new Vector3(1.1f, 1.35f, 1f);
            var sr = vGo.AddComponent<SpriteRenderer>();
            sr.sprite = vortexSpr;
            sr.color = new Color(0.88f, 0.25f, 1f, 0.92f);
            sr.sortingOrder = 51;
            riftSpins.Add(vGo.transform);
        }
        riftVortexRoot.SetActive(false);

        // 8. Kelopak bunga ungu lembut beterbangan di halaman istana
        Sprite glowSpr = GetRadialGlowSprite();
        for (int i = 0; i < 24; i++)
        {
            var pGo = new GameObject("PalacePetal_" + i);
            pGo.transform.SetParent(worldRoot, false);
            Vector3 pPos = new Vector3(Random.Range(-14f, 15f), Random.Range(-3.2f, 2.8f), 0f);
            pGo.transform.position = pPos;
            float sz = Random.Range(0.14f, 0.28f);
            pGo.transform.localScale = new Vector3(sz, sz, 1f);
            var psr = pGo.AddComponent<SpriteRenderer>();
            psr.sprite = glowSpr;
            psr.color = new Color(0.92f, 0.78f, 1f, Random.Range(0.45f, 0.85f));
            psr.sortingOrder = 120;
            petalTransforms.Add(pGo.transform);
            petalBasePos.Add(pPos);
        }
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

        // Floating [ ! ] marker above Elora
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

        // Top Center Objective Pill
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
        txtObjective.text = "PROLOG MASA KECIL  •  Istana Asteria (Sebelum Kehancuran)";

        // Top-Left Control Hint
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

        // Top-Right Skip Prolog Button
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

        // Fullscreen Fade Overlay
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

        // Title Card (for Time-skip transition)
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
                "Dahulu kala, sebelum dunia retak menjadi abu dan bayangan... langit Istana Asteria masih berwarna ungu senja yang hangat.",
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

        txtObjective.text = "Kenangan 1 / 3  •  Temui Elora di Taman Blossom";
        isCutscene = false;
    }

    private void Update()
    {
        float t = Time.time;

        // Animate drifting petals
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

        // Spin cataclysm rift if active
        for (int i = 0; i < riftSpins.Count; i++)
        {
            if (riftSpins[i] != null)
                riftSpins[i].Rotate(0f, 0f, (i % 2 == 0 ? 95f : -160f) * Time.deltaTime);
        }

        // Bob Elora & Marker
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
        float ty = Mathf.Clamp(playerTr.position.y + 0.9f, -0.4f, 1.5f);
        mainCam.transform.position = Vector3.Lerp(
            mainCam.transform.position,
            new Vector3(tx, ty, -10f),
            Time.deltaTime * 5.2f);
    }

    private void CheckStoryTriggers()
    {
        if (eloraTr == null || storyStep >= 3) return;
        float dist = Vector2.Distance(playerTr.position, eloraTr.position);
        if (dist > 1.75f) return;

        if (storyStep == 0)
            StartCoroutine(MemoryBeat1GardenRoutine());
        else if (storyStep == 1)
            StartCoroutine(MemoryBeat2FountainRoutine());
        else if (storyStep == 2)
            StartCoroutine(MemoryBeat3CollapseRoutine());
    }

    private IEnumerator MemoryBeat1GardenRoutine()
    {
        isCutscene = true;
        storyStep = 1;
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Kak Aether! Katanya ksatria istana paling hebat juga mulai dari pedang kayu, lho. Ayo tanding lagi—kali ini jangan bilang kalah karena jubah!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Taman Bunga Istana",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_sparring",
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "AETHER (KECIL)",
                "Ksatria sejati itu bukan yang pedangnya paling tajam, Elora. Tapi yang tahu siapa yang harus dijaga meski tangannya cuma memegang kayu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "Taman Bunga Istana",
                new Color(0.45f, 0.35f, 0.88f, 1f),
                isFlashbackTint: true,
                centerCGResource: "Story/Childhood/Chars/duo_sparring",
                voicePitch: 1.15f),
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Hmph, Kakak pintar banget memutar kata... Tapi lihat deh—pedang kayu ini nggak seberat wajah serius Kakak barusan!",
                "Story/Childhood/Chars/elora_kid_expr_shy",
                "Taman Bunga Istana",
                new Color(0.85f, 0.42f, 0.95f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.25f)
        });

        // Walk Elora toward Fountain
        yield return MoveEloraTo(eloraSpots[1], 4.2f);
        txtObjective.text = "Kenangan 2 / 3  •  Temui Elora di Air Mancur Cahaya";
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
                "Kak... kalau suatu hari langit istana ini berubah gelap dan semua lentera padam, kakak nggak bakal ninggalin aku sendirian, kan?",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Air Mancur Cahaya",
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

        // Walk Elora toward Eastern Arch
        yield return MoveEloraTo(eloraSpots[2], 4.5f);
        txtObjective.text = "Kenangan 3 / 3  •  Ikuti Elora menuju Gerbang Timur";
        isCutscene = false;
    }

    private IEnumerator MemoryBeat3CollapseRoutine()
    {
        isCutscene = true;
        storyStep = 3;
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        FaceEachOther();

        // Langit tiba-tiba retak & musik berubah kelam!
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
        if (worldSkyTintSr != null) worldSkyTintSr.color = new Color(0.08f, 0.02f, 0.14f, 1f);
        StartCoroutine(ShakeCameraRoutine(0.22f, 0.55f));

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "ELORA",
                "Kak Aether...! Langitnya terbelah! Kenapa seluruh cahaya Istana Asteria tersedot ke gerbang itu?!",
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
                "Kata Terakhir Di Depan Kehampaan",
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

        // Fade Elora into violet light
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
                "Rambutku memutih oleh abu, dan tanganku masih belum cukup kuat memegang gema yang tertinggal. Tapi selama aku masih hidup... aku tidak akan menyerah.",
                "Stage1/aether_pixel_portrait",
                "Echoes of the Last Flame",
                new Color(0.55f, 0.28f, 0.92f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f)
        });

        // Show Title Card: BORN AFTER THE END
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
