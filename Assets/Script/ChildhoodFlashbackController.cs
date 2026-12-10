using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ChildhoodFlashbackController — Prolog Aether Kecil di Kerajaan Asteria (Hierarchy-First):
/// Membaca tata letak Area1_HalamanIstana, Area2_DalamIstana, YoungAether, YoungElora,
/// Collider, Waypoint, & Trigger langsung dari Scene Hierarchy StoryScene.unity (agar bisa
/// digeser, diperbesar, dan diedit manual di Hierarchy/Scene View), dengan fallback otomatis.
/// </summary>
public class ChildhoodFlashbackController : MonoBehaviour
{
    [Header("Hierarchy Roots (Auto-Bound if Empty)")]
    [SerializeField] private GameObject townRoot;
    [SerializeField] private GameObject courtyardRoot;
    [SerializeField] private GameObject interiorRoot;
    [SerializeField] private Transform playerTr;
    [SerializeField] private Transform eloraTr;
    [SerializeField] private GameObject townGateBeaconMarker;
    [SerializeField] private GameObject gateBeaconMarker;
    [SerializeField] private GameObject riftVortexRoot;

    [Header("Hierarchy Waypoints & Triggers (Auto-Bound)")]
    [SerializeField] private Transform townSpawnTr;
    [SerializeField] private Transform spotMarketTr;
    [SerializeField] private Transform spotNoblePlazaTr;
    [SerializeField] private Transform triggerTownExitTr;
    [SerializeField] private Transform courtyardSpawnTr;
    [SerializeField] private Transform spotTrainingTr;
    [SerializeField] private Transform spotFountainTr;
    [SerializeField] private Transform triggerKeepEnterTr;
    [SerializeField] private Transform interiorSpawnTr;
    [SerializeField] private Transform triggerInteriorExitTr;
    [SerializeField] private Transform spotThroneTr;

    private class TownNpcEntry
    {
        public string id;
        public string displayName;
        public string portraitResource;
        public Color badgeColor;
        public Transform tr;
        public SpriteRenderer sr;
        public Vector3 baseScale;
        public string spritePrefix;
        public bool hasSideOnly;
        public bool isGuard;
        public float animOffset;
        public string[] dayLines;
        public string[] sunsetLines;
        public Sprite[][] dirFrames; // 0=Down, 1=Left, 2=Right, 3=Up
        public Sprite saluteSprite;
        public float saluteTimer;
        // Kegiatan otonom NPC di kota (patroli, berkeliling, melayani kios)
        public Vector2[] route;
        public float moveSpeed;
        public float pauseDuration;
        public int pauseDir;
        public int wpIndex;
        public float waitTimer;
        public int facingDir;
        public float walkPhase;
        public Vector2 logicalPos;
    }

    private Camera mainCam;
    private SpriteRenderer playerSr;
    private Rigidbody2D playerRb;
    private SpriteRenderer eloraSr;
    private GameObject eloraPromptMarker;
    private GameObject npcTalkPrompt;
    private SpriteRenderer townSkyTintSr;
    private SpriteRenderer townSunsetVeilSr;
    private SpriteRenderer exteriorSkyTintSr;
    private SpriteRenderer interiorBackdropSr;
    private GameObject motesRoot;

    private Sprite sprAetherFront, sprEloraFront;
    private Sprite[][] aetherDirs; // 0=Down, 1=Left, 2=Right, 3=Up (masing-masing 4 frame)
    private Sprite[][] eloraDirs;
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

    private readonly List<Transform> riftSpins = new List<Transform>();
    private readonly List<Transform> moteTransforms = new List<Transform>();
    private readonly List<Vector3> moteBasePos = new List<Vector3>();
    private readonly List<SpriteRenderer> pulseGlows = new List<SpriteRenderer>();
    private readonly List<TownNpcEntry> townNpcs = new List<TownNpcEntry>();
    private TownNpcEntry nearestTownNpc;
    private TownNpcEntry activeTalkingNpc;

    // Story & Zone State
    // activeZone: 0 = Area0_KotaAsteria, 1 = Area1_HalamanIstana, 2 = Area2_DalamIstana
    // storyStep:  0 = Pasar Kota (Siang), 1 = Plaza Bangsawan (Transisi Sore),
    //             2 = Gerbang Timur Kota (Pulang), 3 = Taman Latihan (Halaman Istana),
    //             4 = Alun-Alun Air Mancur (Halaman), 5 = Masuk Istana,
    //             6 = Ruang Tahta (Dalam Istana), 7 = Selesai
    private int activeZone = 0;
    private int storyStep = 0;
    private bool townIsSunset = false;
    private float townSunsetRatio = 0f;
    private bool isCutscene = false;
    private Vector2 moveInput = Vector2.zero;
    private Vector2 lastFacing = Vector2.down;
    private int playerDir = 0;
    private int eloraDir = 0;
    private bool isPlayerMoving = false;
    private bool eloraIsMoving = false;
    private bool eloraFollowingPlayer = true;
    private float walkAnimPhase = 0f;
    private float eloraWalkPhase = 0f;
    private float idleAnimPhase = 0f;
    private Vector2 eloraFlankOffset = new Vector2(0.95f, 0.0f);
    private Vector3 playerBaseScale = new Vector3(0.44f, 0.44f, 1f);
    private Vector3 eloraBaseScale = new Vector3(0.43f, 0.43f, 1f);
    private const float MoveSpeed = 2.85f;
    private const float EloraWalkSpeed = 2.35f;

    // Grand Walled Capital City Bounds & Landmarks (Area0_KotaAsteria)
    private float townMinX = -34.2f;
    private float townMaxX =  34.2f;
    private float townMinY = -20.5f;
    private float townMaxY =  18.8f;
    private Vector2 townSpawnPos        = new Vector2(  0.0f, -17.0f);
    private Vector2 spotMarketPlay      = new Vector2(  6.5f,  -0.8f);
    private Vector2 spotNoblePlaza      = new Vector2(  0.0f,  13.2f);
    private Vector2 townEastGateDoorPos = new Vector2(  0.0f,  17.8f);

    // Monumental Exterior Courtyard Bounds & Landmarks (Area1_HalamanIstana)
    private float outMinX = -25.2f;
    private float outMaxX =  24.2f;
    private float outMinY =  -7.0f;
    private float outMaxY =   4.3f;
    private Vector2 courtyardSpawnPos   = new Vector2(-21.2f, -2.5f);
    private Vector2 courtyardReturnPos  = new Vector2(  0.0f,  2.2f);
    private Vector2 castleKeepDoorPos   = new Vector2(  0.0f,  4.05f);

    // Monumental Interior Palace Bounds & Landmarks (Area2_DalamIstana)
    private float inMinX = -19.2f;
    private float inMaxX =  19.2f;
    private float inMinY =  -6.6f;
    private float inMaxY =   3.1f;
    private Vector2 interiorSpawnPos     = new Vector2(0.0f, -4.8f);
    private Vector2 interiorSouthDoorPos = new Vector2(0.0f, -6.35f);

    private Vector2 spotGardenTraining = new Vector2(-9.5f, -1.8f);
    private Vector2 spotFountainPlaza  = new Vector2(12.0f, -2.6f);
    private Vector2 spotThroneRoom     = new Vector2( 0.0f,  1.4f);

    private void Start()
    {
        string sel = PlayerPrefs.GetString("SelectedCharacterName", "Aether");
        string tgt = PlayerPrefs.GetString("TargetSceneName", "");
        if (sel == "Valeria" && tgt != "Stage1_Prologue")
        {
            HidePreplacedPalaceIfAny();
            enabled = false;
            return;
        }

        Time.timeScale = 1f;
        SetupCamera();
        LoadCharacterSprites();

        if (!TryBindSceneHierarchy())
        {
            BuildTownArea();
            BuildExteriorCourtyard();
            BuildInteriorPalace();
            BuildYoungAether();
            BuildYoungElora();
        }

        SyncWaypointsAndBoundsFromHierarchy();
        BindTownNpcCatalogue();
        BuildHUD();
        SetupAudio();

        storyStep = 0;
        townIsSunset = false;
        townSunsetRatio = 0f;

        if (playerTr != null)
            playerTr.position = new Vector3(townSpawnPos.x, townSpawnPos.y, 0f);
        if (eloraTr != null)
            eloraTr.position = new Vector3(townSpawnPos.x + 0.95f, townSpawnPos.y, 0f);
        eloraFollowingPlayer = true;
        eloraFlankOffset = new Vector2(0.95f, 0.0f);
        if (eloraPromptMarker != null)
            eloraPromptMarker.SetActive(false);
        if (townGateBeaconMarker != null)
            townGateBeaconMarker.SetActive(false);
        if (gateBeaconMarker != null)
            gateBeaconMarker.SetActive(false);
        if (riftVortexRoot != null)
            riftVortexRoot.SetActive(false);

        SetZoneActive(0, instant: true);
        if (mainCam != null && playerTr != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 0);

        StartCoroutine(OpeningSequenceRoutine());
    }

    private void HidePreplacedPalaceIfAny()
    {
        var a0 = townRoot      != null ? townRoot      : GameObject.Find("Area0_KotaAsteria");
        var a1 = courtyardRoot != null ? courtyardRoot : GameObject.Find("Area1_HalamanIstana");
        var a2 = interiorRoot  != null ? interiorRoot  : GameObject.Find("Area2_DalamIstana");
        var p  = playerTr      != null ? playerTr.gameObject : GameObject.Find("YoungAether");
        var e  = eloraTr       != null ? eloraTr.gameObject  : GameObject.Find("YoungElora");
        var m  = GameObject.Find("Palace_AmbientMotes");
        if (a0 != null) a0.SetActive(false);
        if (a1 != null) a1.SetActive(false);
        if (a2 != null) a2.SetActive(false);
        if (p != null) p.SetActive(false);
        if (e != null) e.SetActive(false);
        if (m != null) m.SetActive(false);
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
        if (mainCam.orthographicSize < 3.5f || mainCam.orthographicSize > 5.2f)
            mainCam.orthographicSize = 4.6f;
        mainCam.backgroundColor = new Color(0.08f, 0.05f, 0.16f, 1f);
    }

    private void LoadCharacterSprites()
    {
        aetherDirs = Load4DirFrames("aether_chibi", "Story/Childhood/Chars/aether_kid_chibi");
        eloraDirs  = Load4DirFrames("elora_chibi",  "Story/Childhood/Chars/elora_kid_chibi");

        sprAetherFront = aetherDirs[0][0];
        sprEloraFront  = eloraDirs[0][0];
    }

    private Sprite[][] Load4DirFrames(string prefix, string fallbackResource)
    {
        string[] dirKeys = { "down", "left", "right", "up" };
        Sprite fallback = Resources.Load<Sprite>(fallbackResource);
        var table = new Sprite[4][];
        for (int d = 0; d < 4; d++)
        {
            table[d] = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                Sprite s = Resources.Load<Sprite>($"Story/Childhood/Chars/{prefix}_{dirKeys[d]}_{f}");
                table[d][f] = s != null ? s : (f > 0 && table[d][0] != null ? table[d][0] : fallback);
            }
        }
        return table;
    }

    // =========================================================================
    // HIERARCHY-FIRST BINDING (Menggunakan objek asli di Scene Hierarchy)
    // =========================================================================
    private bool TryBindSceneHierarchy()
    {
        if (townRoot == null)      townRoot      = GameObject.Find("Area0_KotaAsteria");
        if (courtyardRoot == null) courtyardRoot = GameObject.Find("Area1_HalamanIstana");
        if (interiorRoot == null)  interiorRoot  = GameObject.Find("Area2_DalamIstana");
        if (courtyardRoot == null || interiorRoot == null) return false;
        if (townRoot == null) BuildTownArea();

        Transform tSky = townRoot.transform.Find("TownSky");
        if (tSky != null) townSkyTintSr = tSky.GetComponent<SpriteRenderer>();
        Transform tVeil = townRoot.transform.Find("TownSunsetVeil");
        if (tVeil != null) townSunsetVeilSr = tVeil.GetComponent<SpriteRenderer>();

        Transform extSky = courtyardRoot.transform.Find("ExteriorSky");
        if (extSky != null) exteriorSkyTintSr = extSky.GetComponent<SpriteRenderer>();

        Transform intBg = interiorRoot.transform.Find("InteriorDarkBackdrop");
        if (intBg != null) interiorBackdropSr = intBg.GetComponent<SpriteRenderer>();

        if (playerTr == null)
        {
            var pGo = GameObject.Find("YoungAether");
            if (pGo != null) playerTr = pGo.transform;
        }
        if (playerTr == null) BuildYoungAether();
        else
        {
            playerBaseScale = playerTr.localScale;
            playerSr = playerTr.GetComponent<SpriteRenderer>();
            if (playerSr != null && playerSr.sprite == null) playerSr.sprite = sprAetherFront;

            playerRb = playerTr.GetComponent<Rigidbody2D>();
            if (playerRb == null) playerRb = playerTr.gameObject.AddComponent<Rigidbody2D>();
            playerRb.bodyType = RigidbodyType2D.Dynamic;
            playerRb.gravityScale = 0f;
            playerRb.drag = 8f;
            playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
            playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = playerTr.GetComponent<Collider2D>();
            if (col == null)
            {
                var c = playerTr.gameObject.AddComponent<CircleCollider2D>();
                c.offset = new Vector2(0f, -0.78f);
                c.radius = 0.34f;
            }
        }

        if (eloraTr == null)
        {
            var eGo = GameObject.Find("YoungElora");
            if (eGo != null) eloraTr = eGo.transform;
        }
        if (eloraTr == null) BuildYoungElora();
        else
        {
            eloraBaseScale = eloraTr.localScale;
            eloraSr = eloraTr.GetComponent<SpriteRenderer>();
            if (eloraSr != null && eloraSr.sprite == null) eloraSr.sprite = sprEloraFront;
            Transform mk = eloraTr.Find("Marker_Talk");
            eloraPromptMarker = mk != null
                ? EnsureWorldMarkerText(mk.gameObject, "[ ! BICARA ]", 3.0f, 200)
                : CreateWorldMarker(eloraTr, "Marker_Talk", "[ ! BICARA ]", new Vector3(0f, 1.56f, 0f), 3.0f, 200);
        }

        if (townGateBeaconMarker == null && townRoot != null)
        {
            Transform tb = townRoot.transform.Find("Town_EastGate/TownGate_EnterMarker")
                        ?? townRoot.transform.Find("TownGate_EnterMarker");
            if (tb != null) townGateBeaconMarker = tb.gameObject;
        }
        if (townGateBeaconMarker != null)
            townGateBeaconMarker = EnsureWorldMarkerText(townGateBeaconMarker, "Menuju Halaman Istana", 3.6f, 220);
        else if (townRoot != null)
            townGateBeaconMarker = CreateWorldMarker(townRoot.transform, "TownGate_EnterMarker", "Menuju Halaman Istana", new Vector3(townEastGateDoorPos.x, townEastGateDoorPos.y + 1.5f, 0f), 3.6f, 220);

        if (gateBeaconMarker == null)
        {
            Transform gb = courtyardRoot.transform.Find("Walls_And_CastleKeep/KeepGate_EnterMarker")
                        ?? courtyardRoot.transform.Find("KeepGate_EnterMarker");
            if (gb != null) gateBeaconMarker = gb.gameObject;
        }
        if (gateBeaconMarker != null)
            gateBeaconMarker = EnsureWorldMarkerText(gateBeaconMarker, "Masuk ke Dalam Istana", 3.6f, 220);
        else
            gateBeaconMarker = CreateWorldMarker(courtyardRoot.transform, "KeepGate_EnterMarker", "Masuk ke Dalam Istana", new Vector3(0f, 5.4f, 0f), 3.6f, 220);

        if (riftVortexRoot == null)
        {
            Transform rv = interiorRoot.transform.Find("Throne_CataclysmRift");
            if (rv != null) riftVortexRoot = rv.gameObject;
        }
        if (riftVortexRoot != null)
        {
            foreach (Transform ch in riftVortexRoot.transform)
                riftSpins.Add(ch);
        }

        pulseGlows.Clear();
        CollectPulseGlows(townRoot.transform);
        CollectPulseGlows(courtyardRoot.transform);
        CollectPulseGlows(interiorRoot.transform);

        motesRoot = GameObject.Find("Palace_AmbientMotes");
        if (motesRoot != null)
        {
            foreach (Transform mt in motesRoot.transform)
            {
                moteTransforms.Add(mt);
                moteBasePos.Add(mt.position);
            }
        }
        else
        {
            CreateAmbientMotes();
        }

        return true;
    }

    private void CollectPulseGlows(Transform root)
    {
        if (root == null) return;
        foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr != null && sr.gameObject.name.Contains("PropHalo"))
                pulseGlows.Add(sr);
        }
    }

    private void SyncWaypointsAndBoundsFromHierarchy()
    {
        var wpRoot = GameObject.Find("Story_Waypoints_And_Triggers");
        if (wpRoot == null) return;

        Transform t = wpRoot.transform;
        if (townSpawnTr == null)           townSpawnTr           = t.Find("Spawn_TownStart");
        if (spotMarketTr == null)          spotMarketTr          = t.Find("Spot_0_MarketPlay");
        if (spotNoblePlazaTr == null)      spotNoblePlazaTr      = t.Find("Spot_0b_NoblePlaza");
        if (triggerTownExitTr == null)     triggerTownExitTr     = t.Find("Trigger_EnterCourtyard");

        if (courtyardSpawnTr == null)      courtyardSpawnTr      = t.Find("Spawn_CourtyardStart");
        if (spotTrainingTr == null)        spotTrainingTr        = t.Find("Spot_1_TrainingYard");
        if (spotFountainTr == null)        spotFountainTr        = t.Find("Spot_2_FountainPlaza");
        if (triggerKeepEnterTr == null)    triggerKeepEnterTr    = t.Find("Trigger_EnterKeepGate");
        if (interiorSpawnTr == null)       interiorSpawnTr       = t.Find("Spawn_InteriorArrival");
        if (triggerInteriorExitTr == null) triggerInteriorExitTr = t.Find("Trigger_ExitToCourtyard");
        if (spotThroneTr == null)          spotThroneTr          = t.Find("Spot_3_ThroneRoom");

        if (townSpawnTr != null)           townSpawnPos          = townSpawnTr.position;
        if (spotMarketTr != null)          spotMarketPlay        = spotMarketTr.position;
        if (spotNoblePlazaTr != null)      spotNoblePlaza        = spotNoblePlazaTr.position;
        if (triggerTownExitTr != null)     townEastGateDoorPos   = triggerTownExitTr.position;

        if (courtyardSpawnTr != null)      courtyardSpawnPos     = courtyardSpawnTr.position;
        if (spotTrainingTr != null)        spotGardenTraining    = spotTrainingTr.position;
        if (spotFountainTr != null)        spotFountainPlaza     = spotFountainTr.position;
        if (triggerKeepEnterTr != null)    castleKeepDoorPos     = triggerKeepEnterTr.position;
        if (interiorSpawnTr != null)       interiorSpawnPos      = interiorSpawnTr.position;
        if (triggerInteriorExitTr != null) interiorSouthDoorPos  = triggerInteriorExitTr.position;
        if (spotThroneTr != null)          spotThroneRoom        = spotThroneTr.position;

        courtyardReturnPos = new Vector2(castleKeepDoorPos.x, castleKeepDoorPos.y - 1.6f);

        Transform tSw = t.Find("Bounds_Town_SW");
        Transform tNe = t.Find("Bounds_Town_NE");
        if (tSw != null && tNe != null)
        {
            townMinX = Mathf.Min(tSw.position.x, tNe.position.x);
            townMaxX = Mathf.Max(tSw.position.x, tNe.position.x);
            townMinY = Mathf.Min(tSw.position.y, tNe.position.y);
            townMaxY = Mathf.Max(tSw.position.y, tNe.position.y);
        }

        Transform outSw = t.Find("Bounds_Courtyard_SW");
        Transform outNe = t.Find("Bounds_Courtyard_NE");
        if (outSw != null && outNe != null)
        {
            outMinX = Mathf.Min(outSw.position.x, outNe.position.x);
            outMaxX = Mathf.Max(outSw.position.x, outNe.position.x);
            outMinY = Mathf.Min(outSw.position.y, outNe.position.y);
            outMaxY = Mathf.Max(outSw.position.y, outNe.position.y);
        }

        Transform inSw = t.Find("Bounds_Interior_SW");
        Transform inNe = t.Find("Bounds_Interior_NE");
        if (inSw != null && inNe != null)
        {
            inMinX = Mathf.Min(inSw.position.x, inNe.position.x);
            inMaxX = Mathf.Max(inSw.position.x, inNe.position.x);
            inMinY = Mathf.Min(inSw.position.y, inNe.position.y);
            inMaxY = Mathf.Max(inSw.position.y, inNe.position.y);
        }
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
    // FALLBACK BUILDERS & TOWN NPC CATALOGUE
    // =========================================================================
    private struct TownNpcSpec
    {
        public string objName, displayName, portrait, prefix;
        public bool hasSideOnly, isGuard;
        public Vector2 pos;
        public float scale;
        public Color badge;
        public string[] dayLines, sunsetLines;
        public Vector2[] route;
        public float moveSpeed, pauseDuration;
        public int pauseDir;
    }

    private void BindTownNpcCatalogue()
    {
        townNpcs.Clear();
        if (townRoot == null) return;

        Transform npcParent = townRoot.transform.Find("Town_NPCs");
        if (npcParent == null)
        {
            var np = new GameObject("Town_NPCs");
            np.transform.SetParent(townRoot.transform, false);
            npcParent = np.transform;
        }

        if (npcTalkPrompt == null)
            npcTalkPrompt = CreateWorldMarker(townRoot.transform, "Npc_InteractPrompt", "[E] Bicara", Vector3.zero, 3.2f, 215);
        npcTalkPrompt.SetActive(false);

        Color cBaker   = new Color(0.92f, 0.78f, 0.48f, 1f);
        Color cFlorist = new Color(0.92f, 0.72f, 0.74f, 1f);
        Color cCitizen = new Color(0.78f, 0.86f, 0.92f, 1f);
        Color cGuard   = new Color(0.78f, 0.80f, 0.88f, 1f);

        var specs = new TownNpcSpec[]
        {
            new TownNpcSpec {
                objName="NPC_Guard_Spear_SouthL", displayName="Prajurit Tombak Gerbang Selatan", portrait="Story/Childhood/Town/portrait_guard_spear",
                prefix="npc_guard_spear", hasSideOnly=false, isGuard=true, pos=new Vector2(-3.2f, -17.2f), scale=1.72f, badge=cGuard,
                route=new[]{ new Vector2(-4.6f, -17.2f), new Vector2(-2.2f, -17.2f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Selamat datang kembali ke dalam Tembok Kota Asteria, Pangeran Aether!", "Jalan utama ini lurus menuju Alun-Alun Air Mancur di pusat kota dan Gerbang Istana di utara." },
                sunsetLines=new[]{ "Gerbang Selatan mulai ditutup untuk senja sore. Silakan naik lurus ke Gerbang Istana di utara, Pangeran!" }
            },
            new TownNpcSpec {
                objName="NPC_Guard_Shield_SouthR", displayName="Prajurit Perisai Gerbang Selatan", portrait="Story/Childhood/Town/portrait_guard_shield",
                prefix="npc_guard_shield", hasSideOnly=false, isGuard=true, pos=new Vector2(3.2f, -17.2f), scale=1.74f, badge=cGuard,
                route=new[]{ new Vector2(4.6f, -17.2f), new Vector2(2.2f, -17.2f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Di sisi kiri kota terdapat Kawasan Bangsawan dan Kafilah Barat; di sisi kanan adalah Alun-Alun Pasar dan Pengrajin." },
                sunsetLines=new[]{ "Sudah sore hari, Tuan Muda. Semoga berjalan-jalan di kota hari ini menyenangkan!" }
            },
            new TownNpcSpec {
                objName="NPC_TownBoy", displayName="Anak Alun-Alun Tengah", portrait="Story/Childhood/Town/portrait_town_boy",
                prefix="npc_town_boy", hasSideOnly=false, isGuard=false, pos=new Vector2(-2.8f, -2.2f), scale=1.34f, badge=cCitizen,
                route=new[]{ new Vector2(-2.6f, -2.0f), new Vector2(-1.6f, -5.8f), new Vector2(1.8f, -5.8f), new Vector2(2.4f, -2.0f) }, moveSpeed=1.85f, pauseDuration=1.4f, pauseDir=3,
                dayLines=new[]{ "Pangeran Aether! Air mancur di pusat kota ini membagi seluruh empat penjuru jalan Asteria dengan rapi!", "Aku paling suka melihat pasar timur yang penuh tenda bunga dan roti manis!" },
                sunsetLines=new[]{ "Sebentar lagi sore gelap nih! Ibuku nyuruh aku cepat pulang dari alun-alun." }
            },
            new TownNpcSpec {
                objName="NPC_TownWoman", displayName="Nyonya Alun-Alun Pusat", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, pos=new Vector2(-5.2f, 1.8f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(-5.2f, 1.8f), new Vector2(-2.6f, 1.8f), new Vector2(-2.6f, -1.0f), new Vector2(-2.6f, 1.8f) }, moveSpeed=1.15f, pauseDuration=2.4f, pauseDir=2,
                dayLines=new[]{ "Betapa indahnya tata kota Kerajaan Asteria saat dilihat dari Alun-Alun Tengah... rapi, sejuk, dan damai." },
                sunsetLines=new[]{ "Ketika senja jatuh, lentera marmer di sepanjang poros utara-selatan menyala bagai bintang jatuh ke bumi." }
            },
            new TownNpcSpec {
                objName="NPC_Baker", displayName="Tukang Roti Blok Barat", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_baker", hasSideOnly=true, isGuard=false, pos=new Vector2(-11.5f, -14.6f), scale=2.25f, badge=cBaker,
                route=new[]{ new Vector2(-11.5f, -14.6f), new Vector2(-9.0f, -14.6f) }, moveSpeed=1.20f, pauseDuration=2.8f, pauseDir=3,
                dayLines=new[]{ "Selamat siang, Pangeran! Oven di blok bakery selatan ini terus memanggang roti madu untuk seluruh distrik barat!", "Roti yang hangat harus disantap bersama orang terkasih sebelum dingin dimakan waktu." },
                sunsetLines=new[]{ "Bara panggangan kami matikan karena hari sudah sore. Segeralah pulang ke istana ya, Yang Mulia!" }
            },
            new TownNpcSpec {
                objName="NPC_BreadWoman", displayName="Bibi Kue Pasar Barat", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_bread_woman", hasSideOnly=true, isGuard=false, pos=new Vector2(-14.2f, -14.6f), scale=2.18f, badge=cBaker,
                route=new[]{ new Vector2(-14.6f, -14.6f), new Vector2(-12.8f, -14.6f) }, moveSpeed=1.10f, pauseDuration=2.5f, pauseDir=3,
                dayLines=new[]{ "Silakan mampir ke blok roti, Tuan Muda! Pai buah di etalase depan baru saja matang!" },
                sunsetLines=new[]{ "Hari mulai sore, jangan lupa membawa pulang Putri Elora sebelum malam turun." }
            },
            new TownNpcSpec {
                objName="NPC_TownMan_WestTrade", displayName="Kepala Kafilah Barat", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, pos=new Vector2(-24.8f, -14.8f), scale=1.65f, badge=cCitizen,
                route=new[]{ new Vector2(-24.2f, -14.8f), new Vector2(-28.4f, -14.8f) }, moveSpeed=1.20f, pauseDuration=2.6f, pauseDir=3,
                dayLines=new[]{ "Kereta barang kami baru tiba dari gerbang luar, siap menyuplai bahan pangan ke seluruh distrik!" },
                sunsetLines=new[]{ "Semua gerobak kuda telah dirapikan sebelum petang. Selamat kembali ke istana, Pangeran!" }
            },
            new TownNpcSpec {
                objName="NPC_TownMan_NobleNW", displayName="Penjaga Taman Bangsawan", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, pos=new Vector2(-11.4f, 2.0f), scale=1.65f, badge=cFlorist,
                route=new[]{ new Vector2(-13.6f, 2.0f), new Vector2(-9.2f, 2.0f) }, moveSpeed=1.15f, pauseDuration=2.4f, pauseDir=3,
                dayLines=new[]{ "Kawasan Kediaman Menara Barat Laut ini selalu terjaga kebersihan tamannya oleh pengurus istana." },
                sunsetLines=new[]{ "Dari taman atas ini, menara istana di utara tampak berkilau keemasan saat senja." }
            },
            new TownNpcSpec {
                objName="NPC_Florist", displayName="Penjual Bunga Pasar Timur", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_florist", hasSideOnly=false, isGuard=false, pos=new Vector2(9.2f, -14.8f), scale=2.85f, badge=cFlorist,
                route=new[]{ new Vector2(7.6f, -14.8f), new Vector2(9.8f, -14.8f) }, moveSpeed=1.15f, pauseDuration=2.4f, pauseDir=3,
                dayLines=new[]{ "Pasar Timur selalu paling hidup di siang hari! Bunga lavender, pita ungu, hingga keramik indah tersusun rapi di sini!", "Putri Elora paling suka mampir ke meja pita sebelah sini." },
                sunsetLines=new[]{ "Sore telah tiba, kelopak bunga kami kumpulkan sebelum malam menyapa." }
            },
            new TownNpcSpec {
                objName="NPC_TownMan_Pottery", displayName="Pedagang Permata & Keramik", portrait="Story/Childhood/Town/portrait_town_man",
                prefix="npc_town_man", hasSideOnly=false, isGuard=false, pos=new Vector2(14.5f, -14.8f), scale=1.65f, badge=cBaker,
                route=new[]{ new Vector2(13.2f, -14.8f), new Vector2(14.8f, -14.8f) }, moveSpeed=1.10f, pauseDuration=2.6f, pauseDir=3,
                dayLines=new[]{ "Kotak perhiasan dan guci biru di sisi timur pasar ini dikirim langsung ke ruang perjamuan istana." },
                sunsetLines=new[]{ "Saat langit sore berubah oranye, permata di etalase ini berkilau indah sekali." }
            },
            new TownNpcSpec {
                objName="NPC_TownWoman_EastPlaza", displayName="Warga Plaza Katedral Timur", portrait="Story/Childhood/Town/portrait_town_woman",
                prefix="npc_town_woman", hasSideOnly=false, isGuard=false, pos=new Vector2(11.4f, 2.0f), scale=1.60f, badge=cFlorist,
                route=new[]{ new Vector2(9.2f, 2.0f), new Vector2(13.6f, 2.0f) }, moveSpeed=1.15f, pauseDuration=2.5f, pauseDir=3,
                dayLines=new[]{ "Alun-Alun Katedral dan Rumah Agung di sisi timur laut ini menjadi tempat warga berdoa untuk kedamaian Asteria." },
                sunsetLines=new[]{ "Semoga doa di malam hari ini selalu melindungi keluarga kerajaan." }
            },
            new TownNpcSpec {
                objName="NPC_TownBoy_East", displayName="Anak Latihan Timur", portrait="Story/Childhood/Town/portrait_town_boy",
                prefix="npc_town_boy", hasSideOnly=false, isGuard=false, pos=new Vector2(25.2f, 1.8f), scale=1.34f, badge=cCitizen,
                route=new[]{ new Vector2(24.6f, 1.8f), new Vector2(29.2f, 1.8f) }, moveSpeed=1.75f, pauseDuration=1.5f, pauseDir=3,
                dayLines=new[]{ "Lihat lapangan tempa & zirah di distrik timur laut ini! Rapi banget berjejer di sebelah bengkel senjata!" },
                sunsetLines=new[]{ "Latihan sore udah selesai, aku mau pulang dulu ke blok timur!" }
            },
            new TownNpcSpec {
                objName="NPC_Guard_Spear_Gate", displayName="Komandan Jaga Gerbang Istana", portrait="Story/Childhood/Town/portrait_guard_spear",
                prefix="npc_guard_spear", hasSideOnly=false, isGuard=true, pos=new Vector2(-3.2f, 16.6f), scale=1.72f, badge=cGuard,
                route=new[]{ new Vector2(-3.6f, 16.6f), new Vector2(-2.0f, 16.6f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Siap hormat, Pangeran Aether! Teras Utara langsung menghadap gerbang Halaman Istana Asteria.", "Silakan berkeliling menikmati kota dulu bersama Putri Elora sampai puas!" },
                sunsetLines=new[]{ "Sudah sore, Pangeran! Gerbang menuju Halaman Istana di puncak tangga utara siap menyambut kepulangan Yang Mulia berdua." }
            },
            new TownNpcSpec {
                objName="NPC_Guard_Shield_Gate", displayName="Prajurit Perisai Teras Istana", portrait="Story/Childhood/Town/portrait_guard_shield",
                prefix="npc_guard_shield", hasSideOnly=false, isGuard=true, pos=new Vector2(3.2f, 16.6f), scale=1.74f, badge=cGuard,
                route=new[]{ new Vector2(3.6f, 16.6f), new Vector2(2.0f, 16.6f) }, moveSpeed=1.05f, pauseDuration=2.6f, pauseDir=0,
                dayLines=new[]{ "Selama perisai kami berdiri di Teras Utara ini, seluruh kota di bawah benteng terjaga penuh." },
                sunsetLines=new[]{ "Senja telah tiba, Tuan Muda. Silakan naik menuju Halaman Istana di sebelah utara." }
            }
        };

        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            RegisterTownNpc(npcParent, s);
        }
    }

    private void RegisterTownNpc(Transform npcParent, TownNpcSpec spec)
    {
        Transform tr = npcParent.Find(spec.objName);
        SpriteRenderer sr;
        Vector3 baseScale;
        if (tr == null)
        {
            var go = new GameObject(spec.objName);
            tr = go.transform;
            tr.SetParent(npcParent, false);
            tr.position = new Vector3(spec.pos.x, spec.pos.y, 0f);
            baseScale = new Vector3(spec.scale, spec.scale, 1f);
            tr.localScale = baseScale;
            sr = go.AddComponent<SpriteRenderer>();
            var ys = go.AddComponent<YSortSprite>();
            ys.Configure(-0.55f, 3, true);
        }
        else
        {
            sr = tr.GetComponent<SpriteRenderer>();
            if (sr == null) sr = tr.gameObject.AddComponent<SpriteRenderer>();
            baseScale = tr.localScale;
        }

        if (tr.GetComponent<Collider2D>() == null)
        {
            var npcCol = tr.gameObject.AddComponent<BoxCollider2D>();
            float sx = Mathf.Max(0.25f, Mathf.Abs(baseScale.x));
            float sy = Mathf.Max(0.25f, Mathf.Abs(baseScale.y));
            npcCol.offset = new Vector2(0f, -0.24f);
            npcCol.size = new Vector2(0.56f / sx, 0.36f / sy);
        }

        Sprite[][] dirs = new Sprite[4][];
        string[] dirKeys = spec.hasSideOnly
            ? new[] { "down", "side", "side", "up" }
            : new[] { "down", "left", "right", "up" };

        Sprite fallback = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_down_0");
        for (int d = 0; d < 4; d++)
        {
            dirs[d] = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                Sprite loaded = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_{dirKeys[d]}_{f}");
                dirs[d][f] = loaded != null ? loaded : (f > 0 && dirs[d][0] != null ? dirs[d][0] : fallback);
            }
        }
        if (sr.sprite == null && fallback != null) sr.sprite = fallback;

        Sprite saluteSpr = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_salute");
        if (saluteSpr == null)
            saluteSpr = Resources.Load<Sprite>($"Story/Childhood/Town/{spec.prefix}_action_2");

        townNpcs.Add(new TownNpcEntry
        {
            id = spec.objName,
            displayName = spec.displayName,
            portraitResource = spec.portrait,
            badgeColor = spec.badge,
            tr = tr,
            sr = sr,
            baseScale = baseScale,
            spritePrefix = spec.prefix,
            hasSideOnly = spec.hasSideOnly,
            isGuard = spec.isGuard,
            animOffset = townNpcs.Count * 0.65f,
            dayLines = spec.dayLines,
            sunsetLines = spec.sunsetLines,
            dirFrames = dirs,
            saluteSprite = saluteSpr,
            saluteTimer = 0f,
            route = spec.route,
            moveSpeed = spec.moveSpeed > 0f ? spec.moveSpeed : 1.1f,
            pauseDuration = spec.pauseDuration > 0f ? spec.pauseDuration : 2.2f,
            pauseDir = spec.pauseDir,
            wpIndex = townNpcs.Count % (spec.route != null && spec.route.Length > 0 ? spec.route.Length : 1),
            waitTimer = (townNpcs.Count % 4) * 0.55f,
            facingDir = spec.pauseDir,
            walkPhase = townNpcs.Count * 0.9f,
            logicalPos = new Vector2(tr.position.x, tr.position.y)
        });
    }

    private void BuildTownArea()
    {
        townRoot = new GameObject("Area0_KotaAsteria");
        Transform root = townRoot.transform;

        var skyGo = new GameObject("TownSky");
        skyGo.transform.SetParent(root, false);
        skyGo.transform.position = new Vector3(0f, 0f, 5f);
        skyGo.transform.localScale = new Vector3(130f, 68f, 1f);
        townSkyTintSr = skyGo.AddComponent<SpriteRenderer>();
        townSkyTintSr.sprite = CreateSolidSprite();
        townSkyTintSr.color = new Color(0.56f, 0.78f, 0.96f, 1f);
        townSkyTintSr.sortingOrder = -500;

        var veilGo = new GameObject("TownSunsetVeil");
        veilGo.transform.SetParent(root, false);
        veilGo.transform.position = new Vector3(0f, 0f, -1f);
        veilGo.transform.localScale = new Vector3(130f, 68f, 1f);
        townSunsetVeilSr = veilGo.AddComponent<SpriteRenderer>();
        townSunsetVeilSr.sprite = CreateSolidSprite();
        townSunsetVeilSr.color = new Color(1f, 0.46f, 0.12f, 0f);
        townSunsetVeilSr.sortingOrder = 175;

        Sprite tileCobble = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_path");
        Sprite tileCross  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crossroad");
        Sprite tileCrest  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_gold");
        Sprite tileMarble = Resources.Load<Sprite>("Story/Childhood/Env/tile_marble_check");
        for (int ix = -9; ix <= 5; ix++)
        {
            float gx = ix * 3.15f;
            for (int iy = -2; iy <= 1; iy++)
            {
                float gy = iy * 2.75f - 0.65f;
                Sprite spr = ix >= 1 && tileMarble != null ? tileMarble : tileCobble;
                if (ix == -4 && iy == 0 && tileCross != null) spr = tileCross;
                else if (ix == 3 && iy == 0 && tileCrest != null) spr = tileCrest;
                if (spr == null) continue;
                var tg = new GameObject("TownFloorTile");
                tg.transform.SetParent(root, false);
                tg.transform.position = new Vector3(gx, gy, 0f);
                tg.transform.localScale = new Vector3(3.15f, 3.15f, 1f);
                var tsr = tg.AddComponent<SpriteRenderer>();
                tsr.sprite = spr;
                tsr.sortingOrder = -420;
            }
        }

        // Pasar Barat & Bangunan (skala seimbang terhadap anak tinggi ~1.1 unit)
        SpawnEnvProp(root, "Bldg_Bakery",      "Story/Childhood/Town/bldg_bakery",       new Vector2(-14.6f,  4.8f), 2.25f, 0, true, -2.5f);
        SpawnEnvProp(root, "Bldg_FlowerShop",  "Story/Childhood/Town/bldg_flower_shop",  new Vector2( -5.2f,  4.9f), 2.15f, 0, true, -2.5f);
        SpawnEnvProp(root, "Bldg_PotteryShop", "Story/Childhood/Town/bldg_pottery_shop", new Vector2(-17.8f, -4.4f), 2.20f, 0, true, -2.1f);
        SpawnEnvProp(root, "Bldg_ArmoryShop",  "Story/Childhood/Town/bldg_armory_shop",  new Vector2( -7.4f, -4.6f), 2.25f, 0, true, -2.1f);
        SpawnEnvProp(root, "Bldg_ManorCity",   "Story/Childhood/Town/bldg_manor_city",   new Vector2(  4.5f,  4.8f), 2.35f, 0, true, -2.4f);
        SpawnEnvProp(root, "Bldg_ManorTower",  "Story/Childhood/Town/bldg_manor_tower",  new Vector2( 13.8f,  5.0f), 2.30f, 0, true, -2.6f);

        SpawnEnvProp(root, "Stall_Bakery",       "Story/Childhood/Town/stall_bakery",       new Vector2(-13.8f,  0.9f), 1.85f, 0, true, -0.95f);
        SpawnEnvProp(root, "Bakery_CounterPie",  "Story/Childhood/Town/bakery_counter_pie", new Vector2(-11.4f,  0.5f), 1.65f, 0, true, -0.55f);
        SpawnEnvProp(root, "Bakery_Oven",        "Story/Childhood/Town/bakery_oven",        new Vector2(-17.2f,  1.2f), 1.65f, 0, true, -0.85f);
        SpawnEnvProp(root, "Sign_Bakery",        "Story/Childhood/Town/sign_bakery",        new Vector2(-16.1f,  0.2f), 1.65f, 0, true, -0.45f);
        SpawnEnvProp(root, "Stall_Flower",       "Story/Childhood/Town/stall_flower",       new Vector2( -4.6f,  1.0f), 1.85f, 0, true, -0.85f);
        SpawnEnvProp(root, "Flower_Cart",        "Story/Childhood/Town/flower_cart",        new Vector2( -1.8f,  0.6f), 1.70f, 0, true, -0.75f);
        SpawnEnvProp(root, "Flower_Trellis",     "Story/Childhood/Town/flower_trellis_arch",new Vector2( -7.8f,  1.2f), 1.95f, 0, true, -0.85f);
        SpawnEnvProp(root, "Fountain_Noble",     "Story/Childhood/Town/fountain_noble",     new Vector2(  8.8f,  0.4f), 2.45f, 0, true, -0.90f);
        SpawnEnvProp(root, "Gate_NobleGriffin",  "Story/Childhood/Town/gate_noble_griffin", new Vector2(  8.8f,  3.2f), 2.45f, 0, true, -0.85f);
        SpawnEnvProp(root, "Town_CarriageSide",  "Story/Childhood/Town/town_carriage_side", new Vector2( 11.8f, -5.8f), 2.15f, 0, true, -0.80f);
        SpawnEnvProp(root, "Town_WellRoof",      "Story/Childhood/Town/town_well_roof",     new Vector2( -1.2f, -3.2f), 2.10f, 0, true, -0.75f);
        SpawnEnvProp(root, "Town_NoticeBoard",   "Story/Childhood/Town/town_notice_board",  new Vector2(  2.6f,  1.5f), 2.00f, 0, true, -0.65f);

        SpawnGlowProp(root, "Town_Lamp_W", "Story/Childhood/Town/town_lamp_double", new Vector2(-18.5f, 1.4f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));
        SpawnGlowProp(root, "Town_Lamp_C", "Story/Childhood/Town/town_lamp_double", new Vector2(  2.8f, -3.5f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));
        SpawnGlowProp(root, "Town_Lamp_E", "Story/Childhood/Town/town_lamp_double", new Vector2( 15.2f, 1.4f), 2.25f, new Vector3(0f, 0.35f, 0f), new Color(1f, 0.72f, 0.32f, 0.14f));

        // Kanal Sungai & Jembatan Batu Timur + Gerbang Kota -> Istana
        SpawnEnvProp(root, "Town_Moat_N",       "Story/Childhood/Env/water_moat",         new Vector2(18.2f,  2.5f), 3.8f, -430, false);
        SpawnEnvProp(root, "Town_Moat_M",       "Story/Childhood/Env/water_moat",         new Vector2(18.2f, -1.3f), 3.8f, -430, false);
        SpawnEnvProp(root, "Town_Moat_S",       "Story/Childhood/Env/water_moat",         new Vector2(18.2f, -5.1f), 3.8f, -430, false);
        SpawnEnvProp(root, "Town_Bridge_Main",  "Story/Childhood/Town/town_bridge_large", new Vector2(18.2f, -1.2f), 2.55f, -350, false);
        SpawnEnvProp(root, "Town_Bridge_South", "Story/Childhood/Town/town_bridge_stone", new Vector2(18.2f, -5.2f), 2.45f, -350, false);

        for (int ix = 6; ix <= 9; ix++)
        {
            for (int iy = -2; iy <= 1; iy++)
            {
                if (tileCobble == null) break;
                var tg = new GameObject("EastGateFloor");
                tg.transform.SetParent(root, false);
                tg.transform.position = new Vector3(ix * 3.15f, iy * 2.75f - 0.65f, 0f);
                tg.transform.localScale = new Vector3(3.15f, 3.15f, 1f);
                var tsr = tg.AddComponent<SpriteRenderer>();
                tsr.sprite = tileCobble;
                tsr.sortingOrder = -420;
            }
        }

        SpawnEnvProp(root, "Town_Wall_N",       "Story/Childhood/Town/town_wall_rampart", new Vector2(21.4f,  2.2f), 2.95f, -265, false);
        SpawnEnvProp(root, "Town_Gatehouse",    "Story/Childhood/Town/town_gatehouse",    new Vector2(24.6f,  2.0f), 3.15f, -260, false);
        SpawnEnvProp(root, "Town_Tower_R",      "Story/Childhood/Town/town_tower",        new Vector2(28.0f,  2.2f), 2.95f, -258, false);
        townGateBeaconMarker = CreateWorldMarker(root, "TownGate_EnterMarker", ">> PULANG KE HALAMAN ISTANA <<", new Vector3(townEastGateDoorPos.x, townEastGateDoorPos.y + 1.5f, 0f), 3.4f, 220);
        townGateBeaconMarker.SetActive(false);
    }

    private void BuildExteriorCourtyard()
    {
        courtyardRoot = new GameObject("Area1_HalamanIstana");
        Transform root = courtyardRoot.transform;

        var skyGo = new GameObject("ExteriorSky");
        skyGo.transform.SetParent(root, false);
        skyGo.transform.position = new Vector3(-0.5f, 1.5f, 5f);
        skyGo.transform.localScale = new Vector3(78f, 42f, 1f);
        exteriorSkyTintSr = skyGo.AddComponent<SpriteRenderer>();
        exteriorSkyTintSr.sprite = CreateSolidSprite();
        exteriorSkyTintSr.color = new Color(0.08f, 0.05f, 0.16f, 1f);
        exteriorSkyTintSr.sortingOrder = -500;

        Sprite tileCobble = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_dark");
        if (tileCobble == null) tileCobble = Resources.Load<Sprite>("Story/Childhood/Env/tile_cobble_path");
        Sprite tileCrest  = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_ornate");

        const float stepX = 2.98f;
        const float stepY = 2.46f;
        for (int ix = -9; ix <= 9; ix++)
        {
            float gx = ix * stepX;
            for (int iy = -3; iy <= 2; iy++)
            {
                float gy = iy * stepY - 0.65f;
                if (tileCobble != null)
                {
                    var tGo = new GameObject("ExtFloorTile");
                    tGo.transform.SetParent(root, false);
                    tGo.transform.position = new Vector3(gx, gy, 0f);
                    tGo.transform.localScale = new Vector3(3.20f, 3.20f, 1f);
                    var tsr = tGo.AddComponent<SpriteRenderer>();
                    tsr.sprite = tileCobble;
                    tsr.sortingOrder = -420;
                }

                bool isCrest = (ix == 0 && (iy == -2 || iy == -1 || iy == 0 || iy == 1))
                            || (ix == 4 && iy == 0);
                if (isCrest && tileCrest != null)
                {
                    var mGo = new GameObject("ExtCrestTile");
                    mGo.transform.SetParent(root, false);
                    mGo.transform.position = new Vector3(gx, gy, 0f);
                    mGo.transform.localScale = new Vector3(2.80f, 2.80f, 1f);
                    var msr = mGo.AddComponent<SpriteRenderer>();
                    msr.sprite = tileCrest;
                    msr.sortingOrder = -410;
                }
            }
        }

        Sprite carpetBlock = Resources.Load<Sprite>("Story/Childhood/Env/carpet_purple");
        if (carpetBlock != null)
        {
            float[] keepCarpetYs = { 1.85f, 3.70f };
            for (int i = 0; i < keepCarpetYs.Length; i++)
            {
                var cGo = new GameObject("KeepGateEntryCarpet_" + i);
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(0.0f, keepCarpetYs[i], 0f);
                cGo.transform.localScale = new Vector3(3.2f, 2.9f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpetBlock;
                csr.sortingOrder = -355;
            }
        }

        // Parit & Jembatan
        SpawnEnvProp(root, "Moat_N", "Story/Childhood/Env/water_moat", new Vector2(-27.8f, 1.5f), 3.8f, -430, false);
        SpawnEnvProp(root, "Moat_M", "Story/Childhood/Env/water_moat", new Vector2(-27.8f, -2.1f), 3.8f, -430, false);
        SpawnEnvProp(root, "Moat_S", "Story/Childhood/Env/water_moat", new Vector2(-27.8f, -5.7f), 3.8f, -430, false);
        SpawnEnvProp(root, "West_Drawbridge", "Story/Childhood/Env/drawbridge", new Vector2(-26.5f, -2.3f), 3.6f, -350, false);
        SpawnEnvProp(root, "West_Bridge", "Story/Childhood/Env/bridge_stone", new Vector2(-26.5f, 1.9f), 3.4f, -350, false);

        // Fasad Luar Istana Raksasa (Monumental Scale!)
        SpawnEnvProp(root, "UpperSanctum_L", "Story/Childhood/Env/castle_gatehouse", new Vector2(-6.5f, 11.0f), 5.6f, -295, false);
        SpawnEnvProp(root, "UpperSanctum_R", "Story/Childhood/Env/castle_gatehouse", new Vector2( 6.5f, 11.0f), 5.6f, -295, false);
        SpawnEnvProp(root, "Spire_HighL1", "Story/Childhood/Env/spire_gothic_2", new Vector2(-3.8f, 12.6f), 6.0f, -285, false);
        SpawnEnvProp(root, "Spire_HighR1", "Story/Childhood/Env/spire_gothic_2", new Vector2( 3.8f, 12.6f), 6.0f, -285, false);
        SpawnEnvProp(root, "Spire_OuterL", "Story/Childhood/Env/spire_gothic_1", new Vector2(-14.5f, 10.6f), 5.8f, -285, false);
        SpawnEnvProp(root, "Spire_OuterR", "Story/Childhood/Env/spire_gothic_1", new Vector2( 14.5f, 10.6f), 5.8f, -285, false);

        SpawnEnvProp(root, "Castle_MainKeepGate", "Story/Childhood/Env/castle_keep_gate", new Vector2(0.0f, 6.2f), 6.5f, -250, false);
        SpawnEnvProp(root, "Tower_KeepL", "Story/Childhood/Env/tower_purple_2", new Vector2(-7.4f, 7.2f), 6.2f, -245, false);
        SpawnEnvProp(root, "Tower_KeepR", "Story/Childhood/Env/tower_purple_2", new Vector2( 7.4f, 7.2f), 6.2f, -245, false);
        SpawnEnvProp(root, "Wall_Gargoyle_W", "Story/Childhood/Env/fortress_wall_gargoyle", new Vector2(-13.8f, 6.0f), 5.6f, -260, false);
        SpawnEnvProp(root, "Wall_Gargoyle_E", "Story/Childhood/Env/fortress_wall_gargoyle", new Vector2( 13.8f, 6.0f), 5.6f, -260, false);
        SpawnEnvProp(root, "Gatehouse_Wing_W", "Story/Childhood/Env/castle_gatehouse", new Vector2(-22.2f, 5.8f), 5.4f, -260, false);
        SpawnEnvProp(root, "Gatehouse_Wing_E", "Story/Childhood/Env/castle_gatehouse", new Vector2( 22.2f, 5.8f), 5.4f, -260, false);
        SpawnEnvProp(root, "Tower_Outer_W", "Story/Childhood/Env/tower_purple_1", new Vector2(-26.2f, 7.0f), 6.0f, -245, false);
        SpawnEnvProp(root, "Tower_Outer_E", "Story/Childhood/Env/tower_purple_1", new Vector2( 26.2f, 7.0f), 6.0f, -245, false);

        SpawnEnvProp(root, "GateGuard_L", "Story/Childhood/Env/armor_guard_1", new Vector2(-2.4f, 3.8f), 2.6f, 0, true, -0.75f);
        SpawnEnvProp(root, "GateGuard_R", "Story/Childhood/Env/armor_guard_2", new Vector2( 2.4f, 3.8f), 2.6f, 0, true, -0.75f);
        SpawnGlowProp(root, "Brazier_KeepL", "Story/Childhood/Env/brazier_purple_1", new Vector2(-3.6f, 3.6f), 2.8f, Vector3.zero, new Color(0.85f, 0.42f, 1.0f, 0.42f));
        SpawnGlowProp(root, "Brazier_KeepR", "Story/Childhood/Env/brazier_purple_1", new Vector2( 3.6f, 3.6f), 2.8f, Vector3.zero, new Color(0.85f, 0.42f, 1.0f, 0.42f));
        SpawnGlowProp(root, "Lamp_KeepL", "Story/Childhood/Env/lamp_single", new Vector2(-3.1f, 0.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.40f));
        SpawnGlowProp(root, "Lamp_KeepR", "Story/Childhood/Env/lamp_single", new Vector2( 3.1f, 0.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.40f));
        gateBeaconMarker = CreateWorldMarker(root, "KeepGate_EnterMarker", ">> MASUK KE DALAM ISTANA <<", new Vector3(0.0f, 5.4f, 0f), 3.4f, 220);
        gateBeaconMarker.SetActive(false);

        // Sayap Kiri - Zona Kedatangan Kereta, Taman Istana, & Lapangan Latih (jalur y=-2.5 lapang)
        SpawnEnvProp(root, "RoyalCarriage", "Story/Childhood/Env/carriage_royal", new Vector2(-21.0f, 2.2f), 3.3f, 0, true, -0.85f);
        SpawnEnvProp(root, "NoticeBoard", "Story/Childhood/Env/notice_board", new Vector2(-23.0f, -0.4f), 2.7f, 0, true, -0.65f);
        SpawnEnvProp(root, "Cart_Supply", "Story/Childhood/Env/cart_wood", new Vector2(-22.2f, -5.6f), 2.7f, 0, true, -0.60f);
        SpawnEnvProp(root, "Barrels_W", "Story/Childhood/Env/barrels", new Vector2(-19.8f, -5.8f), 2.4f, 0, true, -0.5f);

        SpawnEnvProp(root, "GardenGazebo", "Story/Childhood/Env/gazebo_stone", new Vector2(-15.6f, 2.0f), 4.2f, 0, true, -1.6f);
        SpawnEnvProp(root, "Bush_GardenNW", "Story/Childhood/Env/bush_round_3", new Vector2(-18.1f, -0.1f), 2.5f, 0, true, -0.55f);
        SpawnEnvProp(root, "Statue_LionGazebo", "Story/Childhood/Env/statue_lion_front", new Vector2(-13.1f, 2.3f), 2.5f, 0, true, -0.75f);
        SpawnEnvProp(root, "Bush_WG1", "Story/Childhood/Env/bush_round_1", new Vector2(-17.8f, -4.8f), 2.4f, 0, true, -0.55f);
        SpawnEnvProp(root, "Bush_WG2", "Story/Childhood/Env/bush_round_2", new Vector2(-13.4f, -4.8f), 2.4f, 0, true, -0.55f);
        SpawnEnvProp(root, "Bench_WestGarden", "Story/Childhood/Env/bench_stone", new Vector2(-15.6f, -4.3f), 2.7f, 0, true, -0.5f);
        SpawnEnvProp(root, "FlowerBed_W1", "Story/Childhood/Env/flower_bed_long", new Vector2(-15.6f, -5.6f), 2.9f, 0, true, -0.55f);
        SpawnEnvProp(root, "FlowerBed_W2", "Story/Childhood/Env/flower_bed_sm_1", new Vector2(-11.8f, -5.4f), 2.7f, 0, true, -0.5f);

        SpawnEnvProp(root, "RoyalTent", "Story/Childhood/Env/tent_royal", new Vector2(-9.5f, 2.3f), 3.8f, 0, true, -1.2f);
        SpawnEnvProp(root, "Dummy_1", "Story/Childhood/Env/dummy_1", new Vector2(-10.8f, -0.2f), 2.5f, 0, true, -0.6f);
        SpawnEnvProp(root, "Dummy_2", "Story/Childhood/Env/dummy_2", new Vector2(-8.4f, -0.2f), 2.5f, 0, true, -0.6f);
        SpawnEnvProp(root, "Target_1", "Story/Childhood/Env/target_1", new Vector2(-5.8f, 2.2f), 2.5f, 0, true, -0.5f);
        SpawnEnvProp(root, "Target_2", "Story/Childhood/Env/target_2", new Vector2(-4.6f, 2.2f), 2.5f, 0, true, -0.5f);
        SpawnEnvProp(root, "Rack_Swords", "Story/Childhood/Env/rack_swords", new Vector2(-5.8f, -0.1f), 2.5f, 0, true, -0.5f);
        SpawnEnvProp(root, "Rack_Spears", "Story/Childhood/Env/rack_spears", new Vector2(-4.5f, -0.1f), 2.5f, 0, true, -0.55f);
        SpawnEnvProp(root, "Crates_W", "Story/Childhood/Env/crates", new Vector2(-7.2f, -5.8f), 2.5f, 0, true, -0.5f);
        SpawnGlowProp(root, "Lamp_W1", "Story/Childhood/Env/lamp_double", new Vector2(-12.6f, 0.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.42f));
        SpawnGlowProp(root, "Lamp_W2", "Story/Childhood/Env/lamp_double", new Vector2(-4.8f, -4.8f), 3.0f, Vector3.zero, new Color(0.75f, 0.38f, 1.0f, 0.42f));

        // Sayap Kanan - Plaza Air Mancur Kerajaan
        SpawnEnvProp(root, "RoyalFountain", "Story/Childhood/Env/fountain_purple", new Vector2(12.0f, 0.4f), 4.6f, 0, true, -1.6f);
        SpawnEnvProp(root, "Statue_King", "Story/Childhood/Env/statue_king", new Vector2(7.6f, 2.2f), 3.4f, 0, true, -1.3f);
        SpawnEnvProp(root, "Statue_Knight", "Story/Childhood/Env/statue_knight", new Vector2(16.4f, 2.2f), 3.4f, 0, true, -1.3f);
        SpawnEnvProp(root, "Statue_Griffin", "Story/Childhood/Env/statue_griffin", new Vector2(7.6f, -4.6f), 3.2f, 0, true, -1.1f);
        SpawnEnvProp(root, "Statue_Lion", "Story/Childhood/Env/statue_lion", new Vector2(16.4f, -4.6f), 3.2f, 0, true, -0.9f);
        SpawnEnvProp(root, "Bush_EG1", "Story/Childhood/Env/bush_round_1", new Vector2(5.4f, 2.2f), 2.8f, 0, true, -0.45f);
        SpawnEnvProp(root, "Bush_EG2", "Story/Childhood/Env/bush_round_2", new Vector2(18.6f, 2.2f), 2.8f, 0, true, -0.45f);
        SpawnEnvProp(root, "Bush_EG3", "Story/Childhood/Env/bush_round_3", new Vector2(18.6f, -5.2f), 2.8f, 0, true, -0.45f);
        SpawnEnvProp(root, "Gate_South_Main", "Story/Childhood/Env/gate_ornate_lamps", new Vector2(0.0f, -7.8f), 3.6f, 180, false);
        SpawnEnvProp(root, "Balustrade_SL", "Story/Childhood/Env/balustrade_fl_1", new Vector2(-3.95f, -7.9f), 3.7f, 180, false);
        SpawnEnvProp(root, "Balustrade_SR", "Story/Childhood/Env/balustrade_fl_2", new Vector2( 3.95f, -7.9f), 3.7f, 180, false);
        SpawnEnvProp(root, "SouthPot_L", "Story/Childhood/Env/pot_flower_1", new Vector2(-2.95f, -7.0f), 2.3f, 0, true, -0.45f);
        SpawnEnvProp(root, "SouthPot_R", "Story/Childhood/Env/pot_flower_2", new Vector2( 2.95f, -7.0f), 2.3f, 0, true, -0.45f);
        for (int i = 0; i < 6; i++)
        {
            float fx = 7.00f + i * 3.45f;
            SpawnEnvProp(root, "Fence_SW_" + i, "Story/Childhood/Env/fence_iron", new Vector2(-fx, -7.9f), 3.4f, 180, false);
            SpawnEnvProp(root, "Fence_SE_" + i, "Story/Childhood/Env/fence_iron", new Vector2( fx, -7.9f), 3.4f, 180, false);
        }
    }

    private void BuildInteriorPalace()
    {
        interiorRoot = new GameObject("Area2_DalamIstana");
        Transform root = interiorRoot.transform;

        var bgGo = new GameObject("InteriorDarkBackdrop");
        bgGo.transform.SetParent(root, false);
        bgGo.transform.position = new Vector3(0f, 1f, 5f);
        bgGo.transform.localScale = new Vector3(78f, 42f, 1f);
        interiorBackdropSr = bgGo.AddComponent<SpriteRenderer>();
        interiorBackdropSr.sprite = CreateSolidSprite();
        interiorBackdropSr.color = new Color(0.03f, 0.015f, 0.06f, 1f);
        interiorBackdropSr.sortingOrder = -500;

        Sprite frameSpr = CreateSolidSprite();
        var frameGo = new GameObject("HallStoneFrame_Border");
        frameGo.transform.SetParent(root, false);
        frameGo.transform.position = new Vector3(0f, -0.35f, 0f);
        frameGo.transform.localScale = new Vector3(40.2f, 14.8f, 1f);
        var frameSr = frameGo.AddComponent<SpriteRenderer>();
        frameSr.sprite = frameSpr;
        frameSr.color = new Color(0.14f, 0.12f, 0.18f, 1f);
        frameSr.sortingOrder = -450;

        Sprite tileMarble = Resources.Load<Sprite>("Story/Childhood/Env/tile_marble_check");
        Sprite tileCrestAu = Resources.Load<Sprite>("Story/Childhood/Env/tile_crest_gold");

        const float stepX = 3.00f;
        const float stepY = 2.46f;
        for (int ix = -6; ix <= 6; ix++)
        {
            float gx = ix * stepX;
            for (int iy = -2; iy <= 2; iy++)
            {
                float gy = iy * stepY - 1.2f;
                if (tileMarble == null) continue;
                var tGo = new GameObject("IndoorFloorTile");
                tGo.transform.SetParent(root, false);
                tGo.transform.position = new Vector3(gx, gy, 0f);
                tGo.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
                var tsr = tGo.AddComponent<SpriteRenderer>();
                tsr.sprite = tileMarble;
                tsr.sortingOrder = -420;
            }
        }
        if (tileCrestAu != null)
        {
            var cCrest = new GameObject("ThroneThresholdCrest");
            cCrest.transform.SetParent(root, false);
            cCrest.transform.position = new Vector3(0.0f, 3.72f, 0f);
            cCrest.transform.localScale = new Vector3(3.2f, 3.2f, 1f);
            var csr = cCrest.AddComponent<SpriteRenderer>();
            csr.sprite = tileCrestAu;
            csr.sortingOrder = -410;
        }

        Sprite carpetCrimson = Resources.Load<Sprite>("Story/Childhood/Env/carpet_crimson");
        if (carpetCrimson != null)
        {
            for (int i = 0; i < 5; i++)
            {
                var cGo = new GameObject("ThroneAxisCarpet_" + i);
                cGo.transform.SetParent(root, false);
                cGo.transform.position = new Vector3(0.0f, -6.0f + i * 2.15f, 0f);
                cGo.transform.localScale = new Vector3(3.55f, 3.55f, 1f);
                var csr = cGo.AddComponent<SpriteRenderer>();
                csr.sprite = carpetCrimson;
                csr.sortingOrder = -355;
            }
        }

        float[] wallXs = { -17.2f, -12.6f, -8.0f, -3.4f, 3.4f, 8.0f, 12.6f, 17.2f };
        for (int i = 0; i < wallXs.Length; i++)
            SpawnEnvProp(root, "IndoorWallArch_" + i, "Story/Childhood/Env/double_arch_top", new Vector2(wallXs[i], 5.95f), 5.5f, -310, false);

        SpawnEnvProp(root, "Throne_AlcoveDais", "Story/Childhood/Env/alcove_dais", new Vector2(0.0f, 5.55f), 4.9f, -260, false);
        SpawnEnvProp(root, "Royal_Throne", "Story/Childhood/Env/throne_royal", new Vector2(0.0f, 4.70f), 4.1f, 0, true, -1.6f);
        SpawnEnvProp(root, "Banner_ThroneL", "Story/Childhood/Env/banner_fleur_1", new Vector2(-3.25f, 6.00f), 2.8f, -230, false);
        SpawnEnvProp(root, "Banner_ThroneR", "Story/Childhood/Env/banner_fleur_1", new Vector2( 3.25f, 6.00f), 2.8f, -230, false);
        SpawnGlowProp(root, "StainedGlass_L1", "Story/Childhood/Env/stained_glass_1", new Vector2(-7.8f, 5.98f), 2.65f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnGlowProp(root, "StainedGlass_R1", "Story/Childhood/Env/stained_glass_1", new Vector2( 7.8f, 5.98f), 2.65f, Vector3.zero, new Color(0.68f, 0.35f, 1f, 0.45f));
        SpawnEnvProp(root, "Curtain_L1", "Story/Childhood/Env/curtain_crimson", new Vector2(-14.6f, 6.20f), 3.5f, -225, false);
        SpawnEnvProp(root, "Banner_WestCenter", "Story/Childhood/Env/banner_royal_crest", new Vector2(-14.6f, 5.80f), 2.4f, -230, false);
        SpawnEnvProp(root, "WallShield_L", "Story/Childhood/Env/wall_shield_purple", new Vector2(-17.4f, 6.05f), 2.5f, -230, false);
        SpawnEnvProp(root, "WallShield_R", "Story/Childhood/Env/wall_shield_purple", new Vector2( 14.8f, 6.10f), 2.6f, -230, false);
        SpawnEnvProp(root, "Pillar_In_NL1", "Story/Childhood/Env/pillar_gold_3", new Vector2( -4.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_NR1", "Story/Childhood/Env/pillar_gold_3", new Vector2(  4.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_NL2", "Story/Childhood/Env/pillar_gold_1", new Vector2(-10.8f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_NR2", "Story/Childhood/Env/pillar_gold_2", new Vector2( 10.4f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_Corner_NW", "Story/Childhood/Env/pillar_gold_2", new Vector2(-19.0f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_Corner_NE", "Story/Childhood/Env/pillar_gold_1", new Vector2( 19.0f,  4.85f), 5.0f, 0, true, -2.1f);
        SpawnEnvProp(root, "Pillar_In_SL", "Story/Childhood/Env/pillar_gold_2", new Vector2( -4.8f, -3.20f), 4.8f, 0, true, -2.0f);
        SpawnEnvProp(root, "Pillar_In_SR", "Story/Childhood/Env/pillar_gold_1", new Vector2(  4.8f, -3.20f), 4.8f, 0, true, -2.0f);
        SpawnEnvProp(root, "Pillar_Corner_SW", "Story/Childhood/Env/pillar_gold_1", new Vector2(-19.0f, -5.00f), 4.5f, 0, true, -2.0f);
        SpawnEnvProp(root, "Pillar_Corner_SE", "Story/Childhood/Env/pillar_gold_2", new Vector2( 19.0f, -5.00f), 4.5f, 0, true, -2.0f);
        SpawnEnvProp(root, "ThroneGriffin_L", "Story/Childhood/Env/statue_griffin_l", new Vector2(-2.9f, 3.0f), 3.0f, 0, true, -1.0f);
        SpawnEnvProp(root, "ThroneGriffin_R", "Story/Childhood/Env/statue_griffin_r", new Vector2( 2.9f, 3.0f), 3.0f, 0, true, -1.0f);
        SpawnEnvProp(root, "ThroneBrazier_L", "Story/Childhood/Env/brazier_bowl_1", new Vector2(-2.8f, 0.4f), 2.6f, 0, true, -0.55f);
        SpawnEnvProp(root, "ThroneBrazier_R", "Story/Childhood/Env/brazier_bowl_1", new Vector2( 2.8f, 0.4f), 2.6f, 0, true, -0.55f);
        SpawnEnvProp(root, "HallArmor_L1", "Story/Childhood/Env/armor_guard_1", new Vector2(-3.5f, -1.6f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "HallArmor_R1", "Story/Childhood/Env/armor_guard_2", new Vector2( 3.5f, -1.6f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "HallArmor_L2", "Story/Childhood/Env/armor_guard_3", new Vector2(-3.5f, -4.6f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "HallArmor_R2", "Story/Childhood/Env/armor_guard_1", new Vector2( 3.5f, -4.6f), 2.6f, 0, true, -0.8f);

        SpawnEnvProp(root, "BanquetTable_N", "Story/Childhood/Env/table_banquet_chairs", new Vector2(-12.6f, 0.8f), 3.6f, 0, true, -0.95f);
        SpawnEnvProp(root, "Table_Purple_S", "Story/Childhood/Env/table_purple_cloth", new Vector2(-12.6f, -4.0f), 3.3f, 0, true, -0.75f);
        SpawnEnvProp(root, "BookPedestal_1", "Story/Childhood/Env/book_pedestal_1", new Vector2(-17.0f,  2.0f), 2.7f, 0, true, -0.6f);
        SpawnEnvProp(root, "BookPedestal_2", "Story/Childhood/Env/book_pedestal_2", new Vector2(-17.0f, -1.4f), 2.7f, 0, true, -0.6f);
        SpawnEnvProp(root, "RoyalChest_W", "Story/Childhood/Env/chest_gold", new Vector2(-17.6f, -4.9f), 2.6f, 0, true, -0.5f);
        SpawnEnvProp(root, "Plant_W1", "Story/Childhood/Env/plant_indoor_tall", new Vector2(-18.1f,  3.3f), 2.6f, 0, true, -0.8f);
        SpawnEnvProp(root, "Plant_W2", "Story/Childhood/Env/plant_indoor_1",    new Vector2( -7.2f, -5.2f), 2.6f, 0, true, -0.6f);
        SpawnGlowProp(root, "Candelabra_W", "Story/Childhood/Env/candelabra", new Vector2(-7.8f, 2.2f), 3.0f, Vector3.zero, new Color(1f, 0.72f, 0.92f, 0.40f));

        SpawnEnvProp(root, "GrandStair_Indoor", "Story/Childhood/Env/grand_stair_purple", new Vector2(15.0f, 1.85f), 3.9f, 0, true, -1.8f);
        SpawnEnvProp(root, "Table_East", "Story/Childhood/Env/table_purple_cloth", new Vector2(12.6f, -4.0f), 3.3f, 0, true, -0.75f);
        SpawnEnvProp(root, "BookPedestal_E", "Story/Childhood/Env/book_pedestal_1", new Vector2(7.8f, -1.4f), 2.7f, 0, true, -0.6f);
        SpawnEnvProp(root, "RoyalChest_E", "Story/Childhood/Env/chest_gold", new Vector2(17.6f, -4.9f), 2.6f, 0, true, -0.5f);
        SpawnEnvProp(root, "Plant_E1", "Story/Childhood/Env/plant_indoor_2", new Vector2(17.8f, -2.0f), 2.6f, 0, true, -0.6f);
        SpawnEnvProp(root, "Plant_E2", "Story/Childhood/Env/plant_indoor_1", new Vector2( 7.2f, -5.2f), 2.6f, 0, true, -0.6f);
        SpawnGlowProp(root, "Candelabra_E", "Story/Childhood/Env/candelabra", new Vector2(7.8f, 2.2f), 3.0f, Vector3.zero, new Color(1f, 0.72f, 0.92f, 0.40f));

        SpawnEnvProp(root, "SouthDoor_Arch", "Story/Childhood/Env/arch_stone_open", new Vector2(0.0f, -7.2f), 4.5f, 190, false);
        for (int i = 0; i < 5; i++)
        {
            float bx = 3.85f + i * 3.45f;
            SpawnEnvProp(root, "SouthRail_L" + i, "Story/Childhood/Env/balustrade_long", new Vector2(-bx, -7.4f), 3.4f, 190, false);
            SpawnEnvProp(root, "SouthRail_R" + i, "Story/Childhood/Env/balustrade_long", new Vector2( bx, -7.4f), 3.4f, 190, false);
        }

        riftVortexRoot = new GameObject("Throne_CataclysmRift");
        riftVortexRoot.transform.SetParent(root, false);
        riftVortexRoot.transform.position = new Vector3(0.0f, 5.2f, 0f);
        Sprite vortexSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_void_vortex");
        Sprite runicSpr = Resources.Load<Sprite>("Stage1/VFX/vfx_runic_circle");
        if (runicSpr != null)
        {
            var rGo = new GameObject("RiftCircle");
            rGo.transform.SetParent(riftVortexRoot.transform, false);
            rGo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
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
            vGo.transform.localScale = new Vector3(2.4f, 2.7f, 1f);
            var sr = vGo.AddComponent<SpriteRenderer>();
            sr.sprite = vortexSpr;
            sr.color = new Color(0.88f, 0.25f, 1f, 0.95f);
            sr.sortingOrder = 61;
            riftSpins.Add(vGo.transform);
        }
        riftVortexRoot.SetActive(false);

        CreateAmbientMotes();
    }

    private void CreateAmbientMotes()
    {
        motesRoot = new GameObject("Palace_AmbientMotes");
        Sprite glowSpr = GetRadialGlowSprite();
        for (int i = 0; i < 24; i++)
        {
            var pGo = new GameObject("PalaceMote_" + i);
            pGo.transform.SetParent(motesRoot.transform, false);
            Vector3 pPos = new Vector3(Random.Range(-22f, 22f), Random.Range(-5.5f, 4.5f), 0f);
            pGo.transform.position = pPos;
            float sz = Random.Range(0.18f, 0.34f);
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
        Transform tr = SpawnEnvProp(parent, name, path, pos, scale, 0, true, -0.95f);
        if (tr == null) return;

        var halo = new GameObject("PropHalo");
        halo.transform.SetParent(tr, false);
        halo.transform.localPosition = haloLocalOffset;
        halo.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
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

    private void BuildYoungAether()
    {
        var go = new GameObject("YoungAether");
        playerTr = go.transform;
        playerTr.position = new Vector3(courtyardSpawnPos.x, courtyardSpawnPos.y, 0f);
        playerBaseScale = new Vector3(0.44f, 0.44f, 1f);
        playerTr.localScale = playerBaseScale;

        playerSr = go.AddComponent<SpriteRenderer>();
        playerSr.sprite = sprAetherFront;

        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.55f, 5, true);

        playerRb = go.AddComponent<Rigidbody2D>();
        playerRb.bodyType = RigidbodyType2D.Dynamic;
        playerRb.gravityScale = 0f;
        playerRb.drag = 8f;
        playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;
        playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<BoxCollider2D>();
        col.offset = new Vector2(0f, -0.82f);
        col.size = new Vector2(0.80f, 0.62f);

        var sh = new GameObject("Shadow");
        sh.transform.SetParent(playerTr, false);
        sh.transform.localPosition = new Vector3(0f, -1.24f, 0f);
        sh.transform.localScale = new Vector3(1.20f, 0.38f, 1f);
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
        eloraBaseScale = new Vector3(0.43f, 0.43f, 1f);
        eloraTr.localScale = eloraBaseScale;

        eloraSr = go.AddComponent<SpriteRenderer>();
        eloraSr.sprite = sprEloraFront;

        var ys = go.AddComponent<YSortSprite>();
        ys.Configure(-0.54f, 4, true);

        var sh = new GameObject("Shadow");
        sh.transform.SetParent(eloraTr, false);
        sh.transform.localPosition = new Vector3(0f, -1.24f, 0f);
        sh.transform.localScale = new Vector3(1.20f, 0.38f, 1f);
        var shSr = sh.AddComponent<SpriteRenderer>();
        shSr.sprite = GetRadialGlowSprite();
        shSr.color = new Color(0.05f, 0.02f, 0.12f, 0.62f);
        shSr.sortingOrder = -290;

        eloraPromptMarker = CreateWorldMarker(eloraTr, "Marker_Talk", "[ ! BICARA ]", new Vector3(0f, 1.56f, 0f), 3.0f, 200);
    }

    private void SetObjectiveText(string text)
    {
        if (txtObjective != null)
            txtObjective.text = StoryDialogueUI.SanitizeRpgText(text);
    }

    private GameObject EnsureWorldMarkerText(GameObject go, string label, float fontSize, int sortingOrder)
    {
        if (go == null) return null;
        Transform origParent = go.transform.parent;
        Vector3 origLocalPos = go.transform.localPosition;
        Quaternion origLocalRot = go.transform.localRotation;
        Vector3 origLocalScale = go.transform.localScale;
        bool wasActiveSelf = go.activeSelf;

        bool detachedForInit = !go.activeInHierarchy;
        if (detachedForInit)
        {
            go.transform.SetParent(null, false);
            if (!wasActiveSelf) go.SetActive(true);
        }

        var tmp = go.GetComponent<TextMeshPro>();
        if (tmp == null) tmp = go.AddComponent<TextMeshPro>();
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jersey10-Regular SDF")
                          ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null)
        {
            if (tmp.font != font) tmp.font = font;
            if (tmp.fontSharedMaterial == null && font.material != null)
                tmp.fontSharedMaterial = font.material;
        }
        tmp.text = StoryDialogueUI.SanitizeRpgText(label);
        tmp.fontSize = Mathf.Max(fontSize, 3.3f);
        tmp.fontStyle = FontStyles.Normal;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.96f, 0.86f, 0.56f, 1f);
        if (tmp.fontSharedMaterial != null)
        {
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(20, 16, 14, 255);
        }
        var mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = sortingOrder;

        if (detachedForInit)
        {
            if (!wasActiveSelf) go.SetActive(false);
            go.transform.SetParent(origParent, false);
            go.transform.localPosition = origLocalPos;
            go.transform.localRotation = origLocalRot;
            go.transform.localScale = origLocalScale;
        }
        return go;
    }

    private GameObject CreateWorldMarker(Transform parent, string name, string label, Vector3 localPos, float fontSize, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return EnsureWorldMarkerText(go, label, fontSize, sortingOrder);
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
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        TMP_FontAsset rpgFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Jersey10-Regular SDF")
                             ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        Sprite hudStripSpr = Resources.Load<Sprite>("UI/rpg_hud_strip")
                          ?? Resources.Load<Sprite>("UI/btn_fantasy_normal");

        var objGo = new GameObject("ObjBanner", typeof(RectTransform), typeof(Image));
        objGo.transform.SetParent(hudCanvas.transform, false);
        var ort = objGo.GetComponent<RectTransform>();
        ort.anchorMin = new Vector2(0.5f, 1f);
        ort.anchorMax = new Vector2(0.5f, 1f);
        ort.pivot = new Vector2(0.5f, 1f);
        ort.anchoredPosition = new Vector2(0f, -16f);
        ort.sizeDelta = new Vector2(680f, 40f);
        var oImg = objGo.GetComponent<Image>();
        if (hudStripSpr != null) { oImg.sprite = hudStripSpr; oImg.type = Image.Type.Sliced; oImg.color = Color.white; }
        else oImg.color = new Color(0.11f, 0.10f, 0.11f, 0.90f);
        oImg.raycastTarget = false;

        var tGo = new GameObject("TxtObj", typeof(RectTransform), typeof(TextMeshProUGUI));
        tGo.transform.SetParent(objGo.transform, false);
        var trt = tGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(18f, 2f);
        trt.offsetMax = new Vector2(-18f, -2f);
        txtObjective = tGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtObjective.font = rpgFont;
        txtObjective.fontSize = 22f;
        txtObjective.fontStyle = FontStyles.Normal;
        txtObjective.alignment = TextAlignmentOptions.Center;
        txtObjective.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        txtObjective.raycastTarget = false;

        var badgeGo = new GameObject("ZoneBadge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(hudCanvas.transform, false);
        var brt = badgeGo.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(20f, -16f);
        brt.sizeDelta = new Vector2(250f, 40f);
        var bImg = badgeGo.GetComponent<Image>();
        if (hudStripSpr != null) { bImg.sprite = hudStripSpr; bImg.type = Image.Type.Sliced; bImg.color = Color.white; }
        else bImg.color = new Color(0.11f, 0.10f, 0.11f, 0.90f);
        bImg.raycastTarget = false;

        var btGo = new GameObject("TxtZone", typeof(RectTransform), typeof(TextMeshProUGUI));
        btGo.transform.SetParent(badgeGo.transform, false);
        var btrt = btGo.GetComponent<RectTransform>();
        btrt.anchorMin = Vector2.zero;
        btrt.anchorMax = Vector2.one;
        btrt.offsetMin = new Vector2(14f, 2f);
        btrt.offsetMax = new Vector2(-14f, -2f);
        txtZoneBadge = btGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtZoneBadge.font = rpgFont;
        txtZoneBadge.fontSize = 22f;
        txtZoneBadge.fontStyle = FontStyles.Normal;
        txtZoneBadge.alignment = TextAlignmentOptions.Center;
        txtZoneBadge.color = new Color(0.93f, 0.82f, 0.52f, 1f);
        txtZoneBadge.text = "Kota Asteria";
        txtZoneBadge.raycastTarget = false;

        var hintGo = new GameObject("HintBox", typeof(RectTransform), typeof(Image));
        hintGo.transform.SetParent(hudCanvas.transform, false);
        var hrt = hintGo.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0f, 1f);
        hrt.anchorMax = new Vector2(0f, 1f);
        hrt.pivot = new Vector2(0f, 1f);
        hrt.anchoredPosition = new Vector2(20f, -62f);
        hrt.sizeDelta = new Vector2(310f, 30f);
        var hImg = hintGo.GetComponent<Image>();
        if (hudStripSpr != null) { hImg.sprite = hudStripSpr; hImg.type = Image.Type.Sliced; hImg.color = new Color(1f, 1f, 1f, 0.84f); }
        else hImg.color = new Color(0.09f, 0.08f, 0.09f, 0.78f);
        hImg.raycastTarget = false;

        var htGo = new GameObject("TxtHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        htGo.transform.SetParent(hintGo.transform, false);
        var htrt = htGo.GetComponent<RectTransform>();
        htrt.anchorMin = Vector2.zero;
        htrt.anchorMax = Vector2.one;
        htrt.offsetMin = new Vector2(12f, 2f);
        htrt.offsetMax = new Vector2(-12f, -2f);
        txtHint = htGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtHint.font = rpgFont;
        txtHint.fontSize = 18f;
        txtHint.fontStyle = FontStyles.Normal;
        txtHint.alignment = TextAlignmentOptions.Center;
        txtHint.color = new Color(0.82f, 0.78f, 0.71f, 1f);
        txtHint.text = "Gerak: WASD/Panah   Bicara: [E]";
        txtHint.raycastTarget = false;

        var skipGo = new GameObject("BtnSkipPrologue", typeof(RectTransform), typeof(Image), typeof(Button));
        skipGo.transform.SetParent(hudCanvas.transform, false);
        var srt = skipGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(1f, 1f);
        srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(1f, 1f);
        srt.anchoredPosition = new Vector2(-20f, -16f);
        srt.sizeDelta = new Vector2(160f, 38f);
        var sImg = skipGo.GetComponent<Image>();
        if (hudStripSpr != null) { sImg.sprite = hudStripSpr; sImg.type = Image.Type.Sliced; sImg.color = Color.white; }
        else sImg.color = new Color(0.11f, 0.10f, 0.11f, 0.90f);
        skipGo.GetComponent<Button>().onClick.AddListener(SkipToStage1Prologue);

        var stGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
        stGo.transform.SetParent(skipGo.transform, false);
        var stRT = stGo.GetComponent<RectTransform>();
        stRT.anchorMin = Vector2.zero;
        stRT.anchorMax = Vector2.one;
        stRT.offsetMin = Vector2.zero;
        stRT.offsetMax = Vector2.zero;
        var stTmp = stGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) stTmp.font = rpgFont;
        stTmp.fontSize = 20f;
        stTmp.fontStyle = FontStyles.Normal;
        stTmp.alignment = TextAlignmentOptions.Center;
        stTmp.color = new Color(0.90f, 0.84f, 0.70f, 1f);
        stTmp.text = "Lewati [Esc]";

        var fGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
        fGo.transform.SetParent(hudCanvas.transform, false);
        var frt = fGo.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        fadeOverlay = fGo.GetComponent<Image>();
        fadeOverlay.color = new Color(0.04f, 0.03f, 0.04f, 1f);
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
        tmRT.sizeDelta = new Vector2(1100f, 96f);
        tmRT.anchoredPosition = new Vector2(0f, 26f);
        txtTitleMain = tmGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtTitleMain.font = rpgFont;
        txtTitleMain.fontSize = 66f;
        txtTitleMain.fontStyle = FontStyles.Normal;
        txtTitleMain.alignment = TextAlignmentOptions.Center;
        txtTitleMain.color = new Color(0.95f, 0.91f, 0.82f, 0f);
        txtTitleMain.characterSpacing = 5f;
        txtTitleMain.text = "BORN AFTER THE END";

        var tsGo = new GameObject("SubTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        tsGo.transform.SetParent(titleCardRoot.transform, false);
        var tsRT = tsGo.GetComponent<RectTransform>();
        tsRT.anchorMin = new Vector2(0.5f, 0.5f);
        tsRT.anchorMax = new Vector2(0.5f, 0.5f);
        tsRT.sizeDelta = new Vector2(1000f, 48f);
        tsRT.anchoredPosition = new Vector2(0f, -34f);
        txtTitleSub = tsGo.GetComponent<TextMeshProUGUI>();
        if (rpgFont != null) txtTitleSub.font = rpgFont;
        txtTitleSub.fontSize = 28f;
        txtTitleSub.fontStyle = FontStyles.Normal;
        txtTitleSub.alignment = TextAlignmentOptions.Center;
        txtTitleSub.color = new Color(0.88f, 0.76f, 0.48f, 0f);
        txtTitleSub.text = "Sepuluh Tahun Kemudian";
        titleCardRoot.SetActive(false);
    }

    // =========================================================================
    // ZONE TRANSITIONS (KOTA ASTERIA <-> HALAMAN ISTANA <-> DALAM ISTANA)
    // =========================================================================
    private void SetZoneActive(int zone, bool instant)
    {
        activeZone = zone;
        if (townRoot != null)      townRoot.SetActive(zone == 0);
        if (courtyardRoot != null) courtyardRoot.SetActive(zone == 1);
        if (interiorRoot != null)  interiorRoot.SetActive(zone == 2);

        if (zone != 0 && npcTalkPrompt != null)
            npcTalkPrompt.SetActive(false);

        if (mainCam != null)
        {
            if (zone == 0)
            {
                Color dayBg    = new Color(0.54f, 0.76f, 0.94f, 1f);
                Color sunsetBg = new Color(0.32f, 0.16f, 0.25f, 1f);
                mainCam.backgroundColor = Color.Lerp(dayBg, sunsetBg, townSunsetRatio);
            }
            else if (zone == 1)
            {
                mainCam.backgroundColor = new Color(0.08f, 0.05f, 0.16f, 1f);
            }
            else
            {
                mainCam.backgroundColor = new Color(0.03f, 0.015f, 0.06f, 1f);
            }
        }

        if (txtZoneBadge != null)
        {
            if (zone == 0)
                txtZoneBadge.text = townIsSunset
                    ? "Kota Asteria - Senja"
                    : "Kota Asteria";
            else if (zone == 1)
                txtZoneBadge.text = "Halaman Istana";
            else
                txtZoneBadge.text = "Dalam Istana";
        }
    }

    private IEnumerator TransitionTownToSunsetRoutine(float duration)
    {
        townIsSunset = true;
        Color dayBg       = new Color(0.54f, 0.76f, 0.94f, 1f);
        Color sunsetBg    = new Color(0.34f, 0.15f, 0.22f, 1f);
        Color daySky      = new Color(0.56f, 0.78f, 0.96f, 1f);
        Color sunsetSky   = new Color(0.72f, 0.34f, 0.28f, 1f);
        Color veilStart   = new Color(1.00f, 0.46f, 0.12f, 0.00f);
        Color veilTarget  = new Color(1.00f, 0.44f, 0.10f, 0.23f);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            townSunsetRatio = u;
            if (mainCam != null && activeZone == 0)
                mainCam.backgroundColor = Color.Lerp(dayBg, sunsetBg, u);
            if (townSkyTintSr != null)
                townSkyTintSr.color = Color.Lerp(daySky, sunsetSky, u);
            if (townSunsetVeilSr != null)
                townSunsetVeilSr.color = Color.Lerp(veilStart, veilTarget, u);
            yield return null;
        }
        townSunsetRatio = 1f;
        SetZoneActive(0, instant: true);
    }

    private IEnumerator TransitionTownToCourtyardRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        AudioClip chime = Resources.Load<AudioClip>("Audio/star_1");
        if (chime != null && sfxSource != null) sfxSource.PlayOneShot(chime, 0.75f);

        yield return FadeScreenRoutine(0f, 1f, 0.45f);

        SetZoneActive(1, instant: false);
        playerTr.position = new Vector3(courtyardSpawnPos.x, courtyardSpawnPos.y, 0f);
        lastFacing = Vector2.right;
        playerDir = 2;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(courtyardSpawnPos.x - 0.35f, courtyardSpawnPos.y + 0.85f, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(-0.35f, 0.78f);
            eloraDir = 2;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[2][0]; eloraSr.flipX = false; }
            if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 1);

        yield return FadeScreenRoutine(1f, 0f, 0.48f);

        SetObjectiveText("Jelajahi Halaman Istana menuju Lapangan Latihan");
        isCutscene = false;
    }

    private IEnumerator TransitionToInteriorPalaceRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        AudioClip chime = Resources.Load<AudioClip>("Audio/star_1");
        if (chime != null && sfxSource != null) sfxSource.PlayOneShot(chime, 0.75f);

        yield return FadeScreenRoutine(0f, 1f, 0.42f);

        SetZoneActive(2, instant: false);
        playerTr.position = new Vector3(interiorSpawnPos.x, interiorSpawnPos.y, 0f);
        lastFacing = Vector2.up;
        playerDir = 3;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(interiorSpawnPos.x + 0.95f, interiorSpawnPos.y, 0f);
            eloraFollowingPlayer = true;
            eloraFlankOffset = new Vector2(0.95f, 0.0f);
            eloraDir = 3;
            if (eloraSr != null && eloraDirs != null) { eloraSr.sprite = eloraDirs[3][0]; eloraSr.flipX = false; }
            if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        }

        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 2);

        yield return FadeScreenRoutine(1f, 0f, 0.45f);

        SetObjectiveText("Melangkah menuju Singgasana Istana bersama Elora");
        isCutscene = false;
    }

    private IEnumerator TransitionBackToCourtyardRoutine()
    {
        isCutscene = true;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;

        yield return FadeScreenRoutine(0f, 1f, 0.35f);

        SetZoneActive(1, instant: false);
        playerTr.position = new Vector3(courtyardReturnPos.x, courtyardReturnPos.y, 0f);
        lastFacing = Vector2.down;
        UpdateKidSpriteDirection(lastFacing);

        if (eloraTr != null)
        {
            eloraTr.gameObject.SetActive(true);
            eloraTr.position = new Vector3(courtyardReturnPos.x + 0.95f, courtyardReturnPos.y, 0f);
            eloraFollowingPlayer = true;
            eloraDir = 0;
        }
        if (gateBeaconMarker != null) gateBeaconMarker.SetActive(true);
        if (mainCam != null)
            mainCam.transform.position = ComputeClampedCameraTarget(playerTr.position, 1);

        yield return FadeScreenRoutine(1f, 0f, 0.35f);
        SetObjectiveText("Masuk kembali lewat Gerbang Istana di Utara");
        isCutscene = false;
    }

    // =========================================================================
    // STORY & GAMEPLAY LOOP
    // =========================================================================
    private IEnumerator OpeningSequenceRoutine()
    {
        isCutscene = true;
        yield return FadeScreenRoutine(1f, 0f, 0.7f);
        SetObjectiveText("Jalan-jalan bersama Elora menuju Alun-Alun Tengah");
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
                Mathf.Sin(t * 0.7f + i * 0.8f) * 0.65f,
                Mathf.Cos(t * 0.55f + i * 1.1f) * 0.40f,
                0f);
        }

        for (int i = 0; i < pulseGlows.Count; i++)
        {
            var g = pulseGlows[i];
            if (g == null || !g.gameObject.activeInHierarchy) continue;
            Color c = g.color;
            bool inTownDay = activeZone == 0 && !townIsSunset;
            c.a = inTownDay
                ? 0.08f + 0.04f * Mathf.Sin(t * 2.5f + i)
                : 0.28f + 0.14f * Mathf.Sin(t * 3.1f + i * 1.4f);
            g.color = c;
        }

        for (int i = 0; i < riftSpins.Count; i++)
        {
            if (riftSpins[i] != null)
                riftSpins[i].Rotate(0f, 0f, (i % 2 == 0 ? 95f : -160f) * Time.deltaTime);
        }

        if (eloraPromptMarker != null && eloraPromptMarker.activeInHierarchy)
            eloraPromptMarker.transform.localPosition = new Vector3(0f, 1.56f + Mathf.Sin(t * 3.8f) * 0.08f, 0f);

        if (townGateBeaconMarker != null && townGateBeaconMarker.activeInHierarchy)
        {
            Vector3 p = townGateBeaconMarker.transform.position;
            townGateBeaconMarker.transform.position = new Vector3(townEastGateDoorPos.x, townEastGateDoorPos.y + 1.45f + Mathf.Sin(t * 3.5f) * 0.10f, p.z);
        }

        if (gateBeaconMarker != null && gateBeaconMarker.activeInHierarchy)
        {
            Vector3 p = gateBeaconMarker.transform.position;
            gateBeaconMarker.transform.position = new Vector3(castleKeepDoorPos.x, castleKeepDoorPos.y + 1.35f + Mathf.Sin(t * 3.5f) * 0.10f, p.z);
        }

        idleAnimPhase += Time.deltaTime;
        UpdateEloraCompanionFollow();
        AnimateEloraIdle();
        if (activeZone == 0) AnimateTownNpcs();

        if (Input.GetKeyDown(KeyCode.Escape) && !isCutscene)
        {
            SkipToStage1Prologue();
            return;
        }

        UpdateCameraFollow();

        if (isCutscene || playerTr == null)
        {
            moveInput = Vector2.zero;
            isPlayerMoving = false;
            if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);
            AnimateAetherIdle();
            return;
        }

        ReadMovementInputAndVisuals();
        UpdateTownNpcPrompt();
        CheckZoneTransitionsAndStory();
    }

    private void AnimateTownNpcs()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < townNpcs.Count; i++)
        {
            var n = townNpcs[i];
            if (n.tr == null || n.sr == null || n.dirFrames == null) continue;

            float phase = idleAnimPhase + n.animOffset;
            if (n.saluteTimer > 0f) n.saluteTimer = Mathf.Max(0f, n.saluteTimer - dt);

            bool isTalking = (activeTalkingNpc == n);
            bool isSaluting = n.saluteTimer > 0f;
            float distToPlayer = playerTr != null ? Vector2.Distance((Vector2)playerTr.position, n.logicalPos) : 99f;
            bool playerNear = distToPlayer < (n.isGuard ? 3.25f : 2.35f);
            bool isMoving = false;
            Vector2 toPlayer = playerTr != null ? ((Vector2)playerTr.position - n.logicalPos) : Vector2.down;

            if (isTalking || isSaluting || playerNear || isCutscene)
            {
                n.tr.position = new Vector3(n.logicalPos.x, n.logicalPos.y, 0f);
                if (n.isGuard && playerTr != null)
                {
                    bool playerBehind = !isSaluting && toPlayer.y > 0.65f && Mathf.Abs(toPlayer.y) >= Mathf.Abs(toPlayer.x) * 0.72f;
                    n.facingDir = playerBehind ? 3 : 0;
                }
                else if ((playerNear || isTalking || isSaluting) && playerTr != null)
                {
                    n.facingDir = (isTalking || isSaluting) ? 0 : VectorToDirIndex(toPlayer);
                }
            }
            else if (n.route != null && n.route.Length > 1)
            {
                if (n.waitTimer > 0f)
                {
                    n.waitTimer -= dt;
                    n.facingDir = n.isGuard ? 0 : n.pauseDir;
                    n.tr.position = new Vector3(n.logicalPos.x, n.logicalPos.y, 0f);
                }
                else
                {
                    Vector2 target = n.route[n.wpIndex];
                    Vector2 toTarget = target - n.logicalPos;
                    if (toTarget.sqrMagnitude < 0.0025f)
                    {
                        n.logicalPos = target;
                        n.tr.position = new Vector3(target.x, target.y, 0f);
                        n.wpIndex = (n.wpIndex + 1) % n.route.Length;
                        n.waitTimer = n.pauseDuration;
                        n.facingDir = n.isGuard ? 0 : n.pauseDir;
                    }
                    else
                    {
                        // Kecepatan berdenyut halus sesuai irama dorongan kaki + pelan lembut saat tiba di titik berhenti
                        float preArc = Mathf.Abs(Mathf.Sin(n.walkPhase * Mathf.PI * 0.5f));
                        float edgeEase = Mathf.Clamp01(toTarget.magnitude * 1.6f);
                        float curSpeed = n.moveSpeed * (0.76f + 0.44f * preArc) * Mathf.Max(0.45f, edgeEase);
                        n.logicalPos = Vector2.MoveTowards(n.logicalPos, target, curSpeed * dt);
                        n.facingDir = VectorToDirIndex(toTarget);
                        n.walkPhase += dt * (5.8f + n.moveSpeed * 1.8f);
                        float stepY = Mathf.Abs(Mathf.Sin(n.walkPhase * Mathf.PI * 0.5f)) * (n.isGuard ? 0.045f : 0.065f);
                        n.tr.position = new Vector3(n.logicalPos.x, n.logicalPos.y + stepY, 0f);
                        isMoving = true;
                    }
                }
            }

            int dir = Mathf.Clamp(n.facingDir, 0, 3);
            if ((isSaluting || isTalking) && n.saluteSprite != null)
            {
                n.sr.sprite = n.saluteSprite;
                n.sr.flipX = n.isGuard && (toPlayer.x > 0.45f) && !isSaluting;
            }
            else
            {
                int frame = isMoving ? (Mathf.FloorToInt(n.walkPhase) % 4) : 0;
                Sprite spr = n.dirFrames[dir][frame];
                if (spr != null) n.sr.sprite = spr;

                if (n.isGuard && (playerNear || isCutscene) && dir == 0)
                    n.sr.flipX = toPlayer.x > 0.35f;
                else
                    n.sr.flipX = n.hasSideOnly && dir == 2;
            }

            if (isSaluting)
            {
                float bowPhase = Mathf.Clamp01(1f - (n.saluteTimer / 0.78f));
                float bow = Mathf.Sin(bowPhase * Mathf.PI);
                float dipY = n.isGuard ? 0.09f : 0.14f;
                float widenX = n.isGuard ? 0.045f : 0.07f;
                float tilt = n.isGuard ? 0f : ((toPlayer.x >= 0f ? -1f : 1f) * bow * 4.5f);
                n.tr.localScale = new Vector3(
                    n.baseScale.x * (1f + bow * widenX),
                    n.baseScale.y * (1f - bow * dipY),
                    1f);
                n.tr.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            else if (isMoving)
            {
                float strideSin = Mathf.Sin(n.walkPhase * Mathf.PI * 0.5f);
                float liftArc = Mathf.Abs(strideSin);
                // Sedikit memantul padat saat kaki menapak tanah (1-liftArc), tidak ditarik melar ke bawah
                float contactSquash = (1f - liftArc) * 0.022f;
                float tilt = strideSin * 2.0f;
                n.tr.localScale = new Vector3(
                    n.baseScale.x * (1f + contactSquash * 0.5f),
                    n.baseScale.y * (1f - contactSquash),
                    1f);
                n.tr.localRotation = Quaternion.Euler(0f, 0f, tilt);
            }
            else
            {
                float breath = Mathf.Sin(phase * 2.2f);
                n.tr.localScale = new Vector3(
                    n.baseScale.x * (1f - breath * 0.015f),
                    n.baseScale.y * (1f + breath * 0.025f),
                    1f);
                n.tr.localRotation = Quaternion.identity;
            }
        }
    }

    private void UpdateTownNpcPrompt()
    {
        nearestTownNpc = null;
        if (activeZone != 0 || playerTr == null)
        {
            if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);
            return;
        }

        float bestDist = 2.15f;
        Vector2 pPos = playerTr.position;
        for (int i = 0; i < townNpcs.Count; i++)
        {
            var n = townNpcs[i];
            if (n.tr == null || !n.tr.gameObject.activeInHierarchy) continue;
            float d = Vector2.Distance(pPos, n.tr.position);
            if (d < bestDist)
            {
                bestDist = d;
                nearestTownNpc = n;
            }
        }

        if (npcTalkPrompt != null)
        {
            if (nearestTownNpc != null)
            {
                npcTalkPrompt.SetActive(true);
                npcTalkPrompt.transform.position = nearestTownNpc.tr.position + new Vector3(0f, 1.38f + Mathf.Sin(Time.time * 4.2f) * 0.06f, 0f);
            }
            else
            {
                npcTalkPrompt.SetActive(false);
            }
        }

        if (nearestTownNpc != null && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)))
        {
            StartCoroutine(TalkToTownNpcRoutine(nearestTownNpc));
        }
    }

    private IEnumerator TalkToTownNpcRoutine(TownNpcEntry npc)
    {
        isCutscene = true;
        activeTalkingNpc = npc;
        npc.saluteTimer = 0.78f;
        moveInput = Vector2.zero;
        if (playerRb != null) playerRb.velocity = Vector2.zero;
        if (npcTalkPrompt != null) npcTalkPrompt.SetActive(false);

        if (npc.tr != null && playerTr != null)
        {
            lastFacing = (npc.tr.position - playerTr.position).normalized;
            playerDir = VectorToDirIndex(lastFacing);
            UpdateKidSpriteDirection(lastFacing);
        }

        // Beri jeda sejenak agar animasi hormat seluruh NPC terlihat jelas sebelum kotak dialog muncul
        yield return new WaitForSeconds(0.42f);

        string[] srcLines = (townIsSunset && npc.sunsetLines != null && npc.sunsetLines.Length > 0)
            ? npc.sunsetLines
            : npc.dayLines;

        var seq = new StoryDialogueUI.DialogueLine[srcLines.Length];
        string loc = townIsSunset ? "Kota Asteria - Senja" : "Kota Asteria";
        for (int i = 0; i < srcLines.Length; i++)
        {
            seq[i] = new StoryDialogueUI.DialogueLine(
                npc.displayName,
                srcLines[i],
                npc.portraitResource,
                loc,
                npc.badgeColor,
                isFlashbackTint: false,
                voicePitch: npc.isGuard ? 0.96f : 1.05f);
        }

        yield return StoryDialogueUI.EnsureInstance().PlayDialogueSequence(seq);
        activeTalkingNpc = null;
        isCutscene = false;
    }

    private void FixedUpdate()
    {
        if (playerTr == null || playerRb == null) return;
        if (isCutscene || moveInput.sqrMagnitude < 0.001f)
        {
            playerRb.velocity = Vector2.zero;
            return;
        }

        Vector2 nextPos = playerRb.position + moveInput * MoveSpeed * Time.fixedDeltaTime;
        if (activeZone == 0)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, townMinX, townMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, townMinY, townMaxY);
        }
        else if (activeZone == 1)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, outMinX, outMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, outMinY, outMaxY);
        }
        else
        {
            nextPos.x = Mathf.Clamp(nextPos.x, inMinX, inMaxX);
            nextPos.y = Mathf.Clamp(nextPos.y, inMinY, inMaxY);
        }
        playerRb.MovePosition(nextPos);
    }

    private void ReadMovementInputAndVisuals()
    {
        float h = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1f : 0f)
                - (Input.GetKey(KeyCode.LeftArrow)  || Input.GetKey(KeyCode.A) ? 1f : 0f);
        float v = (Input.GetKey(KeyCode.UpArrow)    || Input.GetKey(KeyCode.W) ? 1f : 0f)
                - (Input.GetKey(KeyCode.DownArrow)  || Input.GetKey(KeyCode.S) ? 1f : 0f);

        Vector2 dir = new Vector2(h, v);
        if (dir.sqrMagnitude > 1f) dir.Normalize();
        moveInput = dir;

        isPlayerMoving = dir.sqrMagnitude > 0.01f;
        if (isPlayerMoving)
        {
            lastFacing = dir;
            playerDir = VectorToDirIndex(dir);
            walkAnimPhase += Time.deltaTime * 6.4f;
            float bob = Mathf.Abs(Mathf.Sin(walkAnimPhase * Mathf.PI * 0.5f)) * 0.025f;
            playerTr.localScale = new Vector3(playerBaseScale.x, playerBaseScale.y + bob, 1f);
            playerTr.localRotation = Quaternion.identity;
            UpdateKidSpriteDirection(lastFacing);
        }
        else
        {
            AnimateAetherIdle();
        }
    }

    private int VectorToDirIndex(Vector2 dir)
    {
        if (Mathf.Abs(dir.y) > Mathf.Abs(dir.x) * 1.15f)
            return dir.y > 0f ? 3 : 0; // 3=Up, 0=Down
        if (Mathf.Abs(dir.x) > 0.05f)
            return dir.x < 0f ? 1 : 2; // 1=Left, 2=Right
        return 0;
    }

    private int GetCalmIdleFrame(int dir, bool altBeat)
    {
        // Pilih pose paling tenang berdiri (bukan langkah kaki lari) per arah
        switch (dir)
        {
            case 0: return altBeat ? 0 : 2;
            case 1: return 1;
            case 2: return 1;
            case 3: return altBeat ? 0 : 2;
            default: return 0;
        }
    }

    private void AnimateAetherIdle()
    {
        if (playerSr == null || aetherDirs == null) return;
        bool alt = (Mathf.FloorToInt(idleAnimPhase * 0.85f) % 2) == 1;
        int frame = GetCalmIdleFrame(playerDir, alt);
        Sprite s = aetherDirs[playerDir][frame];
        if (s != null) playerSr.sprite = s;
        playerSr.flipX = false;
        if (playerTr != null)
        {
            float breath = Mathf.Sin(idleAnimPhase * 2.8f);
            float sway   = Mathf.Sin(idleAnimPhase * 1.4f) * 1.6f;
            playerTr.localScale = new Vector3(
                playerBaseScale.x * (1f - breath * 0.024f),
                playerBaseScale.y * (1f + breath * 0.042f),
                1f);
            playerTr.localRotation = Quaternion.Euler(0f, 0f, sway);
        }
    }

    private void UpdateEloraCompanionFollow()
    {
        if (!eloraFollowingPlayer || isCutscene || eloraTr == null || !eloraTr.gameObject.activeInHierarchy || playerTr == null)
        {
            if (eloraFollowingPlayer && isCutscene) eloraIsMoving = false;
            return;
        }

        // Hitung posisi berdampingan di sebelah kanan/atas Aether agar selalu berjalan berdua berdampingan!
        Vector2 desiredFlank;
        if (playerDir == 2) desiredFlank = new Vector2(-0.32f, 0.76f);      // Hadap Kanan -> sejajar atas-serong
        else if (playerDir == 1) desiredFlank = new Vector2(0.32f, 0.76f);  // Hadap Kiri  -> sejajar atas-serong
        else desiredFlank = new Vector2(0.95f, -0.04f);                     // Hadap Bawah/Atas -> tepat di samping kanan

        eloraFlankOffset = Vector2.Lerp(eloraFlankOffset, desiredFlank, Time.deltaTime * 4.5f);
        Vector2 target = (Vector2)playerTr.position + eloraFlankOffset;

        if (activeZone == 0)
        {
            target.x = Mathf.Clamp(target.x, townMinX, townMaxX);
            target.y = Mathf.Clamp(target.y, townMinY, townMaxY);
        }
        else if (activeZone == 1)
        {
            target.x = Mathf.Clamp(target.x, outMinX, outMaxX);
            target.y = Mathf.Clamp(target.y, outMinY, outMaxY);
        }
        else
        {
            target.x = Mathf.Clamp(target.x, inMinX, inMaxX);
            target.y = Mathf.Clamp(target.y, inMinY, inMaxY);
        }

        Vector2 cur = eloraTr.position;
        Vector2 toTgt = target - cur;
        float dist = toTgt.magnitude;
        if (dist > 0.12f)
        {
            eloraIsMoving = true;
            float speed = dist > 2.0f
                ? MoveSpeed * 1.48f
                : (isPlayerMoving ? MoveSpeed * 1.02f : MoveSpeed * 0.90f);
            Vector2 next = Vector2.MoveTowards(cur, target, speed * Time.deltaTime);
            eloraTr.position = new Vector3(next.x, next.y, 0f);

            Vector2 lookVec = (dist > 0.75f || !isPlayerMoving) ? toTgt : lastFacing;
            eloraDir = VectorToDirIndex(lookVec);
            eloraWalkPhase += Time.deltaTime * 6.4f;

            if (eloraSr != null && eloraDirs != null)
            {
                Sprite s = eloraDirs[eloraDir][Mathf.FloorToInt(eloraWalkPhase) % 4];
                if (s != null) eloraSr.sprite = s;
                eloraSr.flipX = false;
            }
            float bob = Mathf.Abs(Mathf.Sin(eloraWalkPhase * Mathf.PI * 0.5f)) * 0.025f;
            eloraTr.localScale = new Vector3(eloraBaseScale.x, eloraBaseScale.y + bob, 1f);
            eloraTr.localRotation = Quaternion.identity;
        }
        else
        {
            eloraIsMoving = false;
            eloraDir = playerDir;
        }
    }

    private void AnimateEloraIdle()
    {
        if (eloraIsMoving || eloraTr == null || !eloraTr.gameObject.activeInHierarchy) return;
        if (eloraSr == null || eloraDirs == null) return;

        if (!isCutscene && playerTr != null)
        {
            if (eloraFollowingPlayer)
            {
                eloraDir = playerDir;
            }
            else
            {
                float d = Vector2.Distance(playerTr.position, eloraTr.position);
                if (d < 3.4f)
                    eloraDir = VectorToDirIndex((Vector2)(playerTr.position - eloraTr.position));
                else if (d > 4.0f)
                    eloraDir = 0;
            }
        }

        // Elora baris bawah [0, 1] bergantian lembut (mulut/ekspresi halus, kaki diam rapi)
        int frame = (eloraDir == 0) ? (Mathf.FloorToInt((idleAnimPhase + 0.4f) * 0.9f) % 2) : 1;
        if (eloraDir == 3) frame = (Mathf.FloorToInt(idleAnimPhase * 0.8f) % 2) * 2;
        Sprite s = eloraDirs[eloraDir][frame];
        if (s != null) eloraSr.sprite = s;
        eloraSr.flipX = false;

        float breath = Mathf.Sin((idleAnimPhase + 0.6f) * 2.7f);
        float sway   = Mathf.Sin((idleAnimPhase + 0.6f) * 1.35f) * 1.6f;
        eloraTr.localScale = new Vector3(
            eloraBaseScale.x * (1f - breath * 0.024f),
            eloraBaseScale.y * (1f + breath * 0.042f),
            1f);
        eloraTr.localRotation = Quaternion.Euler(0f, 0f, sway);
    }

    private void UpdateKidSpriteDirection(Vector2 dir)
    {
        if (playerSr == null || aetherDirs == null) return;
        playerDir = VectorToDirIndex(dir);
        int frame = isPlayerMoving ? (Mathf.FloorToInt(walkAnimPhase) % 4) : GetCalmIdleFrame(playerDir, false);
        Sprite s = aetherDirs[playerDir][frame];
        if (s != null) playerSr.sprite = s;
        playerSr.flipX = false;
    }

    private Vector3 ComputeClampedCameraTarget(Vector3 focusPos, int zone)
    {
        float halfH = mainCam != null ? mainCam.orthographicSize : 4.6f;
        float halfW = halfH * (mainCam != null ? mainCam.aspect : 1.7777f);

        float minX = zone == 0 ? townMinX : (zone == 1 ? outMinX : inMinX);
        float maxX = zone == 0 ? townMaxX : (zone == 1 ? outMaxX : inMaxX);
        float minY = zone == 0 ? townMinY : (zone == 1 ? outMinY : inMinY);
        float maxY = zone == 0 ? townMaxY : (zone == 1 ? outMaxY : inMaxY);

        float camMinX = minX + halfW - 2.4f;
        float camMaxX = maxX - halfW + 2.4f;
        if (camMinX > camMaxX) camMinX = camMaxX = (minX + maxX) * 0.5f;

        float camMinY = zone == 0 ? (minY + halfH - 4.2f) : (minY + halfH - 1.6f);
        float camMaxY = zone == 0 ? (maxY - halfH + 7.2f) : (maxY - halfH + 6.2f); // Tampak jelas gerbang selatan & citadel istana utara!
        if (camMinY > camMaxY) camMinY = camMaxY = (minY + maxY) * 0.5f;

        float tx = Mathf.Clamp(focusPos.x, camMinX, camMaxX);
        float ty = Mathf.Clamp(focusPos.y + 1.15f, camMinY, camMaxY);
        return new Vector3(tx, ty, -10f);
    }

    private void UpdateCameraFollow()
    {
        if (mainCam == null || playerTr == null) return;
        Vector3 target = ComputeClampedCameraTarget(playerTr.position, activeZone);
        mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, target, Time.deltaTime * 5.2f);
    }

    private void CheckZoneTransitionsAndStory()
    {
        Vector2 pPos = playerTr.position;

        if (activeZone == 0 && storyStep >= 2)
        {
            bool atTownExit = Mathf.Abs(pPos.x - townEastGateDoorPos.x) <= 2.35f && Mathf.Abs(pPos.y - townEastGateDoorPos.y) <= 2.25f;
            if (atTownExit)
            {
                storyStep = 3;
                if (townGateBeaconMarker != null) townGateBeaconMarker.SetActive(false);
                StartCoroutine(TransitionTownToCourtyardRoutine());
                return;
            }
        }
        else if (activeZone == 1 && storyStep >= 5)
        {
            bool atKeepDoor = Mathf.Abs(pPos.x - castleKeepDoorPos.x) <= 2.15f && pPos.y >= castleKeepDoorPos.y - 0.85f;
            if (atKeepDoor)
            {
                storyStep = 6;
                if (gateBeaconMarker != null) gateBeaconMarker.SetActive(false);
                StartCoroutine(TransitionToInteriorPalaceRoutine());
                return;
            }
        }
        else if (activeZone == 2 && storyStep == 6)
        {
            bool atSouthExit = Mathf.Abs(pPos.x - interiorSouthDoorPos.x) <= 2.0f && pPos.y <= interiorSouthDoorPos.y + 0.35f;
            if (atSouthExit)
            {
                StartCoroutine(TransitionBackToCourtyardRoutine());
                return;
            }
        }

        if (eloraTr == null || !eloraTr.gameObject.activeInHierarchy) return;

        if (activeZone == 0 && storyStep == 0 && (pPos.y >= -3.8f || Vector2.Distance(pPos, spotMarketPlay) <= 2.8f))
            StartCoroutine(MemoryBeat0MarketPlayRoutine());
        else if (activeZone == 0 && storyStep == 1 && pPos.y >= 11.4f)
            StartCoroutine(MemoryBeat0bSunsetReturnRoutine());
        else if (activeZone == 1 && storyStep == 3 && Vector2.Distance(pPos, spotGardenTraining) <= 3.2f)
            StartCoroutine(MemoryBeat1TrainingYardRoutine());
        else if (activeZone == 1 && storyStep == 4 && Vector2.Distance(pPos, spotFountainPlaza) <= 3.6f)
            StartCoroutine(MemoryBeat2FountainRoutine());
        else if (activeZone == 2 && storyStep == 6 && pPos.y >= spotThroneRoom.y - 1.5f)
            StartCoroutine(MemoryBeat3ThroneCollapseRoutine());
    }

    private IEnumerator MemoryBeat0MarketPlayRoutine()
    {
        isCutscene = true;
        storyStep = 1;
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak Aether, cium deh wanginya! Roti madu di toko kue dan pita lavender di toko bunga lagi ramai banget! Ayo kita keliling kota sama-sama!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Pasar & Toko Roti",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Boleh dong. Semua orang di pasar sibuk mengejar waktu... jadi biar kita berdua yang mencuri waktu sebentar buat bersenang-senang.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Pasar & Toko Roti",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.15f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Asyiik! Aku ikut jalan terus di sebelah Kakak ke sana kemari ya! Kalau udah puas ngobrol sama warga atau keliling pasar, nanti kita naik bareng ke Teras Utara!",
                "Story/Childhood/Chars/elora_kid_expr_shy",
                "Pasar & Toko Roti",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.27f)
        });

        eloraFollowingPlayer = true;
        SetObjectiveText("Keliling pasar bersama Elora, lalu naik ke Teras Utara");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat0bSunsetReturnRoutine()
    {
        isCutscene = true;
        storyStep = 2;
        FaceEachOther();

        // Langit perlahan berubah ke senja emas (sore hari)
        yield return StartCoroutine(TransitionTownToSunsetRoutine(1.7f));

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Wah... lihat deh, Kak! Langit di atas atap menara udah berubah oranye! Padahal rasanya baru sebentar kita berkeliling kota berdua...",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Plaza Bangsawan - Senja",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.24f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Waktu memang paling nakal saat kita lagi senang, Elora. Matahari nggak pernah benar-benar menunggu siapa pun, ia selalu tahu kapan harus pulang.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Plaza Bangsawan - Senja",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.14f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Lihat, sudah sore dan lentera marmer sepanjang poros istana mulai menyala. Ayo kita pulang berdua melewati Gerbang Teras Utara sekarang, nanti para pengawal mencari kita.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "Teras Utara",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.13f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Siap, Kak! Ayo jalan bareng menaiki tangga Gerbang Istana di depan!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Teras Utara",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.28f)
        });

        eloraFollowingPlayer = true;
        if (townGateBeaconMarker != null) townGateBeaconMarker.SetActive(true);

        SetObjectiveText("Pulang bersama Elora melewati Gerbang Teras Utara");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat1TrainingYardRoutine()
    {
        isCutscene = true;
        storyStep = 4;
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak Aether! Boneka latihannya udah siap tuh di halaman. Katanya ksatria istana paling hebat juga mulai dari pedang kayu. Ayo tanding sebentar sebelum makan malam!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Lapangan Latihan",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.26f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Ksatria sejati itu bukan yang pedangnya paling tajam, Elora. Tapi yang tahu siapa yang harus dijaga meski tangannya cuma memegang kayu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "Lapangan Latihan",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.15f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Hmph, Kakak pintar banget memutar kata... Yuk kita lanjut jalan berdua ke Air Mancur Cahaya di sebelah timur!",
                "Story/Childhood/Chars/elora_kid_expr_shy",
                "Lapangan Latihan",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.25f)
        });

        eloraFollowingPlayer = true;
        SetObjectiveText("Jalan bersama Elora menuju Alun-Alun Air Mancur");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat2FountainRoutine()
    {
        isCutscene = true;
        storyStep = 5;
        FaceEachOther();

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak... kalau suatu hari langit di atas halaman istana ini berubah gelap dan semua lentera padam, kakak nggak bakal ninggalin aku sendirian, kan?",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Air Mancur Cahaya",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.22f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Dengar ya, Elora. Kalau malam terasa terlalu gelap, jangan tutup matamu. Justru di gelap itulah bintang berani kelihatan.",
                "Story/Childhood/Chars/aether_kid_expr_calm",
                "Halaman Istana",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.14f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Hehe... berarti selama aku masih bisa jalan di samping Kak Aether, malamnya nggak pernah benar-benar gelap! Ayo kita pulang masuk ke dalam istana sama-sama!",
                "Story/Childhood/Chars/elora_kid_expr_happy",
                "Halaman Istana",
                new Color(0.95f, 0.76f, 0.74f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Baik. Ayo masuk berdampingan. Takkan ada akhir yang boleh menyentuhmu sebelum aku berdiri di depanmu.",
                "Story/Childhood/Chars/aether_kid_expr_serious",
                "",
                new Color(0.76f, 0.86f, 0.96f, 1f),
                isFlashbackTint: false,
                voicePitch: 1.12f)
        });

        eloraFollowingPlayer = true;
        if (gateBeaconMarker != null) gateBeaconMarker.SetActive(true);

        SetObjectiveText("Masuk bersama lewat Gerbang Utama Istana di Utara");
        isCutscene = false;
    }

    private IEnumerator MemoryBeat3ThroneCollapseRoutine()
    {
        isCutscene = true;
        eloraFollowingPlayer = false;
        storyStep = 7;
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
        if (interiorBackdropSr != null) interiorBackdropSr.color = new Color(0.015f, 0.008f, 0.03f, 1f);
        StartCoroutine(ShakeCameraRoutine(0.24f, 0.55f));

        var ui = StoryDialogueUI.EnsureInstance();
        yield return ui.PlayDialogueSequence(new StoryDialogueUI.DialogueLine[]
        {
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Kak Aether...! Kaca patri dan atap ruang tahta terbelah! Kenapa seluruh cahaya Istana Asteria tersedot ke pusaran di atas singgasana?!",
                "Story/Childhood/Chars/elora_kid_expr_shock",
                "Ruang Tahta Asteria",
                new Color(0.95f, 0.72f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.28f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Lari ke belakangku, Elora! Pegang tanganku, JANGAN LEPASKAN!",
                "Story/Childhood/Chars/aether_kid_expr_angry",
                "Ruang Tahta Asteria",
                new Color(0.92f, 0.78f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.18f),
            new StoryDialogueUI.DialogueLine(
                "Elora",
                "Maaf, Kak... Ternyata yang padam duluan bukan lenteranya, tapi waktuku. Kalau suatu hari kakak bangun di dunia yang sudah hancur... jangan ikut berhenti bersama masa lalu, ya?",
                "Story/Childhood/Chars/elora_kid_expr_sad",
                "Ruang Tahta Asteria",
                new Color(0.95f, 0.72f, 0.68f, 1f),
                isFlashbackTint: true,
                voicePitch: 1.20f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "ELORA!!",
                "Story/Childhood/Chars/aether_kid_expr_pain",
                "",
                new Color(0.92f, 0.78f, 0.68f, 1f),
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
                "Aether",
                "Orang-orang berjuang agar dunia tidak berakhir. Lucu ya... aku justru baru lahir setelah segalanya berakhir.",
                "Stage1/aether_pixel_portrait",
                "Sepuluh Tahun Kemudian",
                new Color(0.86f, 0.88f, 0.94f, 1f),
                isFlashbackTint: false,
                voicePitch: 0.90f),
            new StoryDialogueUI.DialogueLine(
                "Aether",
                "Ruang tahta dan halaman istana tempat kita tertawa dulu kini tinggal reruntuhan dan bayangan. Tapi selama aku masih hidup... aku akan menjemput kembali gema yang tertinggal.",
                "Stage1/aether_pixel_portrait",
                "Sepuluh Tahun Kemudian",
                new Color(0.86f, 0.88f, 0.94f, 1f),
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
                txtTitleMain.color = new Color(0.95f, 0.91f, 0.82f, a);
                txtTitleSub.color  = new Color(0.88f, 0.76f, 0.48f, a);
                yield return null;
            }
            yield return new WaitForSeconds(1.8f);
            tt = 0f;
            while (tt < 0.6f)
            {
                tt += Time.deltaTime;
                float a = 1f - Mathf.Clamp01(tt / 0.6f);
                txtTitleMain.color = new Color(0.95f, 0.91f, 0.82f, a);
                txtTitleSub.color  = new Color(0.88f, 0.76f, 0.48f, a);
                yield return null;
            }
        }

        LoadNextStage();
    }

    private void FaceEachOther()
    {
        if (playerTr == null || eloraTr == null) return;
        Vector2 delta = (Vector2)(eloraTr.position - playerTr.position);
        playerDir = VectorToDirIndex(delta);
        eloraDir  = VectorToDirIndex(-delta);

        if (playerSr != null && aetherDirs != null)
        {
            playerSr.sprite = aetherDirs[playerDir][GetCalmIdleFrame(playerDir, false)];
            playerSr.flipX = false;
        }
        if (eloraSr != null && eloraDirs != null)
        {
            eloraSr.sprite = eloraDirs[eloraDir][GetCalmIdleFrame(eloraDir, false)];
            eloraSr.flipX = false;
        }
    }

    private IEnumerator MoveEloraPath(Vector2[] waypoints, float speed)
    {
        if (eloraTr == null || waypoints == null || waypoints.Length == 0) yield break;
        eloraIsMoving = true;
        if (eloraPromptMarker != null) eloraPromptMarker.SetActive(false);
        eloraTr.localRotation = Quaternion.identity;

        float ePhase = 0f;
        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector2 target = waypoints[i];
            while (Vector2.Distance(eloraTr.position, target) > 0.10f)
            {
                Vector2 cur = eloraTr.position;
                Vector2 to = (target - cur).normalized;
                eloraTr.position = Vector2.MoveTowards(cur, target, speed * Time.deltaTime);

                ePhase += Time.deltaTime * 6.0f;
                eloraDir = VectorToDirIndex(to);
                if (eloraSr != null && eloraDirs != null)
                {
                    eloraSr.sprite = eloraDirs[eloraDir][Mathf.FloorToInt(ePhase) % 4];
                    eloraSr.flipX = false;
                }
                float bob = Mathf.Abs(Mathf.Sin(ePhase * Mathf.PI * 0.5f)) * 0.025f;
                eloraTr.localScale = new Vector3(eloraBaseScale.x, eloraBaseScale.y + bob, 1f);
                yield return null;
            }
        }

        eloraDir = 0;
        eloraIsMoving = false;
        eloraTr.localScale = eloraBaseScale;
        eloraTr.localRotation = Quaternion.identity;
        if (eloraSr != null && eloraDirs != null)
        {
            eloraSr.sprite = eloraDirs[0][0];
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
        if (isCutscene && storyStep >= 7) return;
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
        Sprite s = Resources.Load<Sprite>("Story/Childhood/Env/solid_white_4x4");
        if (s != null) return s;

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
        Sprite pre = Resources.Load<Sprite>("Story/Childhood/Env/radial_glow_48");
        if (pre != null) { radialGlowSprite = pre; return radialGlowSprite; }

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
