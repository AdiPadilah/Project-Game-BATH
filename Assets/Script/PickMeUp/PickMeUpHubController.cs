using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PickMeUp
{
    public partial class PickMeUpHubController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInit()
        {
            Scene s = SceneManager.GetActiveScene();
            if (s.name == "Hub_Island" && FindFirstObjectByType<PickMeUpHubController>() == null)
                new GameObject("PickMeUpHubController").AddComponent<PickMeUpHubController>();

            SceneManager.sceneLoaded += (scene, mode) =>
            {
                if (scene.name == "Hub_Island" && FindFirstObjectByType<PickMeUpHubController>() == null)
                    new GameObject("PickMeUpHubController").AddComponent<PickMeUpHubController>();
            };
        }

        private class SlotVisual
        {
            public IslandSlotData data;
            public GameObject rootGo;
            public SpriteRenderer sr;
            public SpriteRenderer highlightSr;
            public BoxCollider2D col;
            public TMP_Text labelTxt;
        }

        private partial class RoamingHero
        {
            public HeroInstanceData data;
            public HeroAnimFrames anim;
            public GameObject go;
            public SpriteRenderer sr;
            public TMP_Text statusTxt;
            public Vector2 targetPos;
            public readonly Queue<Vector2> pathWaypoints = new Queue<Vector2>();
            public float waitTimer;
            public float animTime;
            public int facingSign = 1;
            public string activityKind = "Patroli";
            public string idleActivityVerb = "";
        }

        private Camera mainCam;
        private AudioSource sfxSource;
        private AudioSource bgmSource;
        private AudioClip sfxClick, sfxUpgrade, sfxSummon, sfxHorn;

        private readonly List<SlotVisual> slotVisuals = new List<SlotVisual>();
        private readonly List<RoamingHero> roamingHeroes = new List<RoamingHero>();
        private readonly List<Transform> cloudMotes = new List<Transform>();
        private struct MoteState { public Transform tr; public SpriteRenderer sr; public float baseAlpha; public float speedX; public float phase; public float radius; }
        private struct FoliageSway { public Transform tr; public float phase; public float speed; public float amp; }
        private struct AmbientBeacon { public Transform tr; public SpriteRenderer sr; public float phase; public Color baseCol; public float minScale; public float maxScale; public bool isEmber; }
        private readonly List<MoteState> moteStates = new List<MoteState>();
        private readonly List<FoliageSway> foliageSways = new List<FoliageSway>();
        private readonly List<AmbientBeacon> ambientBeacons = new List<AmbientBeacon>();
        private readonly List<Vector2> chimneyOrigins = new List<Vector2>();
        private Transform ambientRoot;
        private float smokeSpawnCd = 0.35f;
        private Vector2 aetherSmoothVel = Vector2.zero;
        private float aetherAnimClock = 0f;
        private float aetherStepDustCd = 0f;
        private RoamingHero manualAetherHero;
        private int aetherFacingDir = 0; // 0:Down, 1:Right, 2:Left, 3:Up

        private Canvas uiCanvas;
        private TMP_Text txtResGold, txtResSoul, txtResOre, txtResFloor, txtResClues, txtLayoutBanner, txtCameraBtn, txtInteractPrompt;
        private GameObject modalRoot, modalContent;
        private GameObject relocateBannerGo, interactPromptGo;
        private SlotVisual nearbySlot;

        private bool isRelocating = false;
        private int relocateSourceSlotId = -1;
        private int selectedHeroIndexInModal = 0;
        private bool memorialTabActive = false;
        private string activeModalKind = "";
        private int activeSlotModalId = -1;
        private float summonAnimLockUntil = 0f;

        // Kamera Master & Aether Follow (bisa zoom-out Overview seluruh Pulau Townia atau ikuti Aether cukup besar)
        private float targetOrthoSize = 10.5f;
        private bool followAether = true;
        private bool isOverviewMode = false;
        private Vector3 freeCamTarget = new Vector3(-6.0f, -18.5f, -10f);
        private bool isDraggingCam = false;
        private Vector3 dragMouseOrigin;
        private Vector3 dragCamOrigin;
        private readonly List<WalkPolygon> walkPolygons = new List<WalkPolygon>();
        private readonly List<WalkCorridor> walkCorridors = new List<WalkCorridor>();
        private readonly List<BlockedEllipse> staticObstacles = new List<BlockedEllipse>();
        private readonly List<BlockedEllipse> dynamicSlotObstacles = new List<BlockedEllipse>();
        private readonly List<BlockedEllipse> dynamicPropObstacles = new List<BlockedEllipse>();
        private readonly List<WallSegment> wallSegments = new List<WallSegment>();
        private readonly List<Vector2> navNodes = new List<Vector2>();
        private readonly List<List<int>> navAdj = new List<List<int>>();

        private struct WalkPolygon { public Vector2 center; public Vector2[] pts; public float patrolRx; public float patrolRy; }
        private struct WalkCorridor { public Vector2 a; public Vector2 b; public float halfWidth; }
        private struct BlockedEllipse { public Vector2 center; public float rx; public float ry; }
        private struct WallSegment { public Vector2 a; public Vector2 b; public float halfThick; }


        private void Start()
        {
            PickMeUpSaveManager.LoadOrCreate();
            SetupCameraAndAudio();
            BuildIslandWorld();
            RefreshSlotVisuals();
            RebuildRoamingHeroes();
            BuildMasterHUD();
            StartCoroutine(CheckAftermathAndIntroRoutine());
        }

        private void SetupCameraAndAudio()
        {
            mainCam = Camera.main ?? FindFirstObjectByType<Camera>();
            if (mainCam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                mainCam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 10.5f;
            targetOrthoSize = 10.5f;
            mainCam.backgroundColor = new Color(0.03f, 0.08f, 0.11f, 1f);
            mainCam.transform.position = new Vector3(-6.0f, -18.5f, -10f);
            freeCamTarget = mainCam.transform.position;

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = 0.28f;

            sfxClick   = Resources.Load<AudioClip>("Audio/ui_click")       ?? Resources.Load<AudioClip>("Audio/sfx_door_chime");
            sfxUpgrade = Resources.Load<AudioClip>("Audio/sfx_anvil_clang") ?? Resources.Load<AudioClip>("Audio/star_3");
            sfxSummon  = Resources.Load<AudioClip>("Audio/sfx_magic_rift")  ?? Resources.Load<AudioClip>("Audio/star_3");
            sfxHorn    = Resources.Load<AudioClip>("Audio/star_3");

            AudioClip bgm = Resources.Load<AudioClip>("Audio/bgm_town_market") ?? Resources.Load<AudioClip>("PlayerAudio/bgm_dark_ambient_loop");
            if (bgm != null) { bgmSource.clip = bgm; bgmSource.Play(); }
        }

        private void PlaySfx(AudioClip clip, float vol = 0.65f, float pitch = 1f)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.pitch = pitch;
                sfxSource.PlayOneShot(clip, vol);
            }
        }

        private void BuildIslandWorld()
        {
            var existingRoot = GameObject.Find("Townia_Root");
            Transform worldRoot = existingRoot != null ? existingRoot.transform : new GameObject("Townia_Root").transform;

            // 1. Latar Hexagonal Master Void (skala 4.6x menutupi kamera Overview)
            Transform hexGroup = worldRoot.Find("Townia_HexVoid");
            if (hexGroup == null)
            {
                hexGroup = new GameObject("Townia_HexVoid").transform;
                hexGroup.SetParent(worldRoot, false);
                Sprite hexSpr = Resources.Load<Sprite>("Hub/Env/townia_hex_void");
                if (hexSpr != null)
                {
                    float tileW = hexSpr.bounds.size.x * 4.58f;
                    float tileH = hexSpr.bounds.size.y * 4.58f;
                    for (int gx = -3; gx <= 3; gx++)
                    {
                        for (int gy = -2; gy <= 2; gy++)
                        {
                            var hg = new GameObject($"HexTile_{gx}_{gy}");
                            hg.transform.SetParent(hexGroup, false);
                            hg.transform.position = new Vector3(gx * tileW, 8.0f + gy * tileH, 0f);
                            hg.transform.localScale = new Vector3(4.60f, 4.60f, 1f);
                            var hsr = hg.AddComponent<SpriteRenderer>();
                            hsr.sprite = hexSpr;
                            hsr.color = new Color(0.92f, 0.98f, 1f, 0.94f);
                            hsr.sortingOrder = -9500;
                        }
                    }
                }
                Sprite glowVoid = GetOrBuildGlowSprite();
                var halo = new GameObject("Void_CyanHalo");
                halo.transform.SetParent(hexGroup, false);
                halo.transform.position = new Vector3(0f, 8.0f, 0f);
                halo.transform.localScale = new Vector3(260f, 260f, 1f);
                var haloSr = halo.AddComponent<SpriteRenderer>();
                haloSr.sprite = glowVoid;
                haloSr.color = new Color(0.14f, 0.85f, 0.88f, 0.25f);
                haloSr.sortingOrder = -9200;
            }

            // 2. Zona Jalan Kaki 5 Kompleks Townia V3
            RebuildWalkRegions(worldRoot.Find("Townia_Compounds"));

            // 3. Partikel energi Townia melayang lembut (orb halus, bukan kotak piksel!)
            Transform motesGroup = worldRoot.Find("SkyMotes");
            Sprite moteSpr = Resources.Load<Sprite>("Hub/Effects/fx_soft_mote") ?? GetOrBuildGlowSprite();
            moteStates.Clear();
            cloudMotes.Clear();
            if (motesGroup != null)
            {
                int mi = 0;
                foreach (Transform ch in motesGroup)
                {
                    var msr = ch.GetComponent<SpriteRenderer>();
                    if (msr != null && moteSpr != null) msr.sprite = moteSpr;
                    moteStates.Add(new MoteState
                    {
                        tr = ch, sr = msr,
                        baseAlpha = msr != null ? msr.color.a : 0.42f,
                        speedX = 0.24f + (mi % 5) * 0.08f,
                        phase = mi * 0.73f,
                        radius = 0.35f + (mi % 3) * 0.18f
                    });
                    cloudMotes.Add(ch);
                    mi++;
                }
            }
            else
            {
                motesGroup = new GameObject("SkyMotes").transform;
                motesGroup.SetParent(worldRoot, false);
                for (int i = 0; i < 65; i++)
                {
                    var mg = new GameObject("SkyMote_" + i);
                    mg.transform.SetParent(motesGroup, false);
                    mg.transform.position = new Vector3(UnityEngine.Random.Range(-70f, 70f), UnityEngine.Random.Range(-70f, 80f), 0f);
                    float sz = UnityEngine.Random.Range(0.70f, 1.55f);
                    mg.transform.localScale = new Vector3(sz, sz, 1f);
                    var msr = mg.AddComponent<SpriteRenderer>();
                    msr.sprite = moteSpr;
                    float ba = UnityEngine.Random.Range(0.28f, 0.62f);
                    msr.color = (i % 3 == 0)
                        ? new Color(1f, 0.88f, 0.56f, ba)
                        : ((i % 3 == 1) ? new Color(0.36f, 0.94f, 0.96f, ba) : new Color(0.76f, 0.60f, 1f, ba));
                    msr.sortingOrder = -9100;
                    moteStates.Add(new MoteState
                    {
                        tr = mg.transform, sr = msr,
                        baseAlpha = ba,
                        speedX = 0.22f + (i % 5) * 0.09f,
                        phase = i * 0.71f,
                        radius = 0.32f + (i % 3) * 0.18f
                    });
                    cloudMotes.Add(mg.transform);
                }
            }

            // 4. Bind 10 slot bangunan di seluruh 5 distrik Townia (hormati posisi manual Scene View!)
            Transform slotsParent = worldRoot.Find("Townia_Slots");
            if (slotsParent == null)
            {
                slotsParent = new GameObject("Townia_Slots").transform;
                slotsParent.SetParent(worldRoot, false);
            }

            Sprite glowSpr = GetOrBuildGlowSprite();
            foreach (var sd in PickMeUpSaveManager.Current.slots)
            {
                var sv = new SlotVisual { data = sd };
                Transform preSlot = null;
                foreach (Transform ch in slotsParent)
                {
                    if (ch.name.StartsWith("Slot_" + sd.slotId + "_")) { preSlot = ch; break; }
                }

                if (preSlot != null)
                {
                    sv.rootGo = preSlot.gameObject;
                    // Hormati posisi geseran manual Master di Unity Scene View!
                    sd.posX = preSlot.position.x;
                    sd.posY = preSlot.position.y;
                }
                else
                {
                    sv.rootGo = new GameObject($"Slot_{sd.slotId}_{sd.label}");
                    sv.rootGo.transform.SetParent(slotsParent, false);
                    sv.rootGo.transform.position = new Vector3(sd.posX, sd.posY, 0f);
                }

                Transform bTr = sv.rootGo.transform.Find("BuildingSprite");
                if (bTr == null)
                {
                    var bGo = new GameObject("BuildingSprite");
                    bGo.transform.SetParent(sv.rootGo.transform, false);
                    bTr = bGo.transform;
                }
                sv.sr = bTr.GetComponent<SpriteRenderer>() ?? bTr.gameObject.AddComponent<SpriteRenderer>();

                Transform hTr = sv.rootGo.transform.Find("SlotHighlightRing");
                if (hTr == null)
                {
                    var hGo = new GameObject("SlotHighlightRing");
                    hGo.transform.SetParent(sv.rootGo.transform, false);
                    hGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                    hGo.transform.localScale = new Vector3(8.50f, 4.40f, 1f);
                    hTr = hGo.transform;
                }
                sv.highlightSr = hTr.GetComponent<SpriteRenderer>() ?? hTr.gameObject.AddComponent<SpriteRenderer>();
                sv.highlightSr.sprite = glowSpr;
                sv.highlightSr.color = new Color(1f, 0.85f, 0.35f, 0f);
                sv.highlightSr.sortingOrder = -210;

                sv.col = sv.rootGo.GetComponent<BoxCollider2D>() ?? sv.rootGo.AddComponent<BoxCollider2D>();
                sv.col.isTrigger = true;

                Transform lTr = sv.rootGo.transform.Find("Label");
                if (lTr == null)
                {
                    var lblGo = new GameObject("Label");
                    lblGo.transform.SetParent(sv.rootGo.transform, false);
                    lblGo.transform.localPosition = new Vector3(0f, -0.75f, 0f);
                    lTr = lblGo.transform;
                }
                sv.labelTxt = lTr.GetComponent<TextMeshPro>() ?? lTr.gameObject.AddComponent<TextMeshPro>();
                if (PickMeUpUIHelper.Font != null) sv.labelTxt.font = PickMeUpUIHelper.Font;
                sv.labelTxt.fontSize = 6.2f;
                sv.labelTxt.alignment = TextAlignmentOptions.Center;
                sv.labelTxt.color = new Color(0.96f, 0.91f, 0.74f, 0.95f);
                sv.labelTxt.outlineWidth = 0.25f;
                sv.labelTxt.outlineColor = new Color(0.06f, 0.04f, 0.10f, 1f);
                var mr = sv.labelTxt.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 190;

                slotVisuals.Add(sv);
            }
        }

        private static int GetTowniaSortingOrder(float x, float y)
        {
            if (y < -4.2f || (y < 0.8f && x >= -16f && x <= 14f))
                return -2500 + Mathf.RoundToInt((-10f - y) * 15f);
            if (x < -33.5f && y >= -9.8f && y < 8.8f) return -3720; // Stair_MainToWest (di atas tangga -3760 & parapet -3800)
            if (x >= 6f && x <= 18f && y >= -2.5f && y < 9.5f) return -3950; // Stair_MainToEast
            if (x >= -10f && x < 5.0f && y >= 25.0f && y < 35.5f) return -7080; // Bridge_JunctionConnector
            if (x >= -2f && y >= 5.0f && y < 46.0f && y < (0.85f * x + 46.5f))
                return -5700 + Mathf.RoundToInt((23f - y) * 10f); // EastCourtyard
            if (x < -2f && y >= 6.0f && y < 34.5f)
                return -4650 + Mathf.RoundToInt((22f - y) * 10f); // WestLower
            if (x >= -10f && x < 12.5f && y >= 33.5f && y < 52.8f && y < (1.10f * x + 46.5f))
                return -7050; // Bridge_WestToSummit
            if (x < -3f && y >= 33.5f && y < 56.5f)
                return -7260 + Mathf.RoundToInt((41f - y) * 5f); // WestUpper
            return -7600 + Mathf.RoundToInt((58f - y) * 10f); // NorthSummit
        }

        private void RebuildWalkRegions(Transform compoundsGroup)
        {
            walkPolygons.Clear();
            walkCorridors.Clear();
            staticObstacles.Clear();
            wallSegments.Clear();

            Vector2 pWLow = new Vector2(-30.5f, 21.0f);
            Vector2 pWUp  = new Vector2(-30.0f, 41.2f);
            Vector2 pEast = new Vector2( 27.5f, 23.0f);
            Vector2 pSum  = new Vector2( 24.0f, 59.5f);

            if (compoundsGroup != null)
            {
                Transform t;
                if ((t = compoundsGroup.Find("Compound_2_WestLower")) != null)   pWLow = t.position;
                if ((t = compoundsGroup.Find("Compound_3_WestUpper")) != null)   pWUp  = t.position;
                if ((t = (compoundsGroup.Find("Compound_4_EastTerrace") ?? compoundsGroup.Find("Compound_4_EastCraft"))) != null) pEast = t.position;
                if ((t = compoundsGroup.Find("Compound_5_NorthSummit")) != null) pSum  = t.position;
            }

            // 1. Plaza Utama Townia (luas mengikuti garis dalam tembok benteng selatan)
            walkPolygons.Add(new WalkPolygon
            {
                center = new Vector2(-6.0f, -24.5f), patrolRx = 28.0f, patrolRy = 14.5f,
                pts = new[]
                {
                    new Vector2(-46.5f,-13.5f), new Vector2(-45.0f,  -4.5f), new Vector2(-22.0f,  -5.0f), new Vector2( -8.5f,  -7.2f),
                    new Vector2( -5.0f, -3.2f), new Vector2( 12.0f,  -3.2f), new Vector2( 16.5f,  -8.5f), new Vector2( 30.5f,  -9.5f),
                    new Vector2( 39.5f,-16.5f), new Vector2( 40.5f, -26.5f), new Vector2( 34.5f, -36.5f), new Vector2( 24.5f, -43.0f),
                    new Vector2( 10.5f,-47.2f), new Vector2( -6.5f, -48.5f), new Vector2(-24.5f, -46.8f), new Vector2(-38.5f, -40.8f),
                    new Vector2(-46.5f,-32.0f), new Vector2(-48.5f, -21.0f)
                }
            });

            // 2. Benteng Barat Bawah (-30.5, 21.0)
            walkPolygons.Add(new WalkPolygon
            {
                center = pWLow + new Vector2(0f, 1.5f), patrolRx = 18.0f, patrolRy = 7.5f,
                pts = new[]
                {
                    pWLow + new Vector2(-15.0f, 10.2f), pWLow + new Vector2( 15.0f, 10.2f),
                    pWLow + new Vector2( 20.5f,  5.5f), pWLow + new Vector2( 20.5f, -1.5f),
                    pWLow + new Vector2( 14.0f, -6.5f), pWLow + new Vector2(  0.0f, -8.8f),
                    pWLow + new Vector2(-14.0f, -6.2f), pWLow + new Vector2(-20.5f, -1.0f),
                    pWLow + new Vector2(-20.5f,  5.5f)
                }
            });

            // 3. Benteng Barat Atas (-30.0, 41.2)
            walkPolygons.Add(new WalkPolygon
            {
                center = pWUp + new Vector2(0f, -0.5f), patrolRx = 16.0f, patrolRy = 4.5f,
                pts = new[]
                {
                    pWUp + new Vector2(-18.0f,  5.6f), pWUp + new Vector2( 16.0f,  5.6f),
                    pWUp + new Vector2( 21.5f,  1.0f), pWUp + new Vector2( 19.5f, -4.4f),
                    pWUp + new Vector2( 11.0f, -6.2f), pWUp + new Vector2(-12.0f, -6.2f),
                    pWUp + new Vector2(-21.0f, -3.4f), pWUp + new Vector2(-21.0f,  2.4f)
                }
            });

            // 4. Pelataran Timur Agung (27.5, 23.0)
            walkPolygons.Add(new WalkPolygon
            {
                center = pEast + new Vector2(-2.0f, -1.5f), patrolRx = 20.0f, patrolRy = 9.0f,
                pts = new[]
                {
                    pEast + new Vector2(-17.0f, 12.2f), pEast + new Vector2( 16.0f, 12.2f),
                    pEast + new Vector2( 24.0f,  6.0f), pEast + new Vector2( 24.0f, -3.5f),
                    pEast + new Vector2( 14.0f,-11.2f), pEast + new Vector2(-10.0f,-15.8f),
                    pEast + new Vector2(-20.5f,-10.5f), pEast + new Vector2(-25.5f, -2.5f),
                    pEast + new Vector2(-24.5f,  6.0f)
                }
            });

            // 5. Puncak Kastil Menara (24.0, 59.5)
            walkPolygons.Add(new WalkPolygon
            {
                center = pSum + new Vector2(0f, 3.8f), patrolRx = 18.0f, patrolRy = 6.0f,
                pts = new[]
                {
                    pSum + new Vector2(-18.0f, 11.0f), pSum + new Vector2( 18.0f, 11.0f),
                    pSum + new Vector2( 24.0f,  6.0f), pSum + new Vector2( 24.0f, -0.5f),
                    pSum + new Vector2( 14.0f, -4.3f), pSum + new Vector2(-14.0f, -4.3f),
                    pSum + new Vector2(-24.0f, -0.5f), pSum + new Vector2(-24.0f,  6.0f)
                }
            });

            // Koridor jalan batu, tangga melingkar podium, tangga antar-benteng, gerbang & jembatan viaduk:
            // A. MainPlaza NW -> Stair_MainToWest Grand Switchback (-41.5, 0.2) -> WestLower Gate (-39.6, 11.5) -> (-38.5, 15.5)
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-37.0f,-10.8f), b = new Vector2(-38.5f, -7.8f), halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-38.5f, -7.8f), b = new Vector2(-43.2f,  0.0f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-43.2f,  0.0f), b = new Vector2(-39.6f,  7.2f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-39.6f,  7.2f), b = new Vector2(-39.6f, 11.5f), halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-39.6f, 11.5f), b = new Vector2(-38.5f, 15.5f), halfWidth = 1.75f });

            // B. MainPlaza Podium Tangga Lengkung Kiri & Kanan -> Stair_MainToEast (11.4, 2.1) -> EastTerrace SW
            walkCorridors.Add(new WalkCorridor { a = new Vector2( -5.8f,-11.5f), b = new Vector2( -8.2f,-10.2f), halfWidth = 1.55f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( -8.2f,-10.2f), b = new Vector2( -7.8f, -7.6f), halfWidth = 1.55f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( -7.8f, -7.6f), b = new Vector2( -6.0f, -4.8f), halfWidth = 1.55f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( -6.0f, -4.8f), b = new Vector2( -2.8f, -2.6f), halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( -2.8f, -2.6f), b = new Vector2(  5.5f, -2.8f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 11.0f,-15.0f), b = new Vector2( 13.2f,-13.6f), halfWidth = 1.55f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 13.2f,-13.6f), b = new Vector2( 14.8f,-11.2f), halfWidth = 1.55f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 14.8f,-11.2f), b = new Vector2( 15.6f, -8.0f), halfWidth = 1.55f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 15.6f, -8.0f), b = new Vector2( 14.6f, -4.2f), halfWidth = 1.55f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 14.6f, -4.2f), b = new Vector2( 12.0f, -2.5f), halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 12.0f, -2.5f), b = new Vector2(  5.5f, -2.8f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(  5.5f, -2.8f), b = new Vector2(  8.8f, -1.8f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 12.0f, -2.5f), b = new Vector2(  8.8f, -1.8f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(  8.8f, -1.8f), b = new Vector2( 14.6f,  7.4f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2( 14.6f,  7.4f), b = new Vector2( 18.2f, 13.5f), halfWidth = 1.75f });

            // C. Junction Hub (-9.5, 34.8) menghubungkan WestLower NE Gate, WestUpper SE Gate, & Bridge_WestToSummit (East West Gate tertutup gerbang batu)
            Vector2 junc = new Vector2(-9.5f, 34.8f);
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-15.5f, 29.5f), b = new Vector2(-13.8f, 33.5f), halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-13.8f, 33.5f), b = junc,                       halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(-17.5f, 38.5f), b = junc,                       halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = junc,                       b = new Vector2(  1.2f, 44.0f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(  1.2f, 44.0f), b = new Vector2(  8.4f, 50.0f), halfWidth = 1.75f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(  8.4f, 50.0f), b = new Vector2(  9.4f, 53.0f), halfWidth = 1.65f });
            walkCorridors.Add(new WalkCorridor { a = new Vector2(  9.4f, 53.0f), b = new Vector2( 12.2f, 57.5f), halfWidth = 1.75f });

            // D. Collider fisik tembok & properti lingkungan (bangunan statis, pohon, pondok, tembok podium, dan parapet)
            wallSegments.Add(new WallSegment { a = new Vector2(-0.8f, -7.8f), b = new Vector2(10.2f, -7.8f), halfThick = 2.05f }); // Main Podium Wall

            // Parapet Teras Atas EastTerrace (terbuka di SW 22.5,19.0 + SE 35.5,21.0 + NE 31.1,27.0)
            wallSegments.Add(new WallSegment { a = new Vector2(13.5f, 22.0f), b = new Vector2(25.0f, 29.0f), halfThick = 0.65f });
            wallSegments.Add(new WallSegment { a = new Vector2(25.0f, 29.0f), b = new Vector2(29.0f, 27.6f), halfThick = 0.65f });
            wallSegments.Add(new WallSegment { a = new Vector2(33.8f, 26.0f), b = new Vector2(39.5f, 24.5f), halfThick = 0.65f });
            wallSegments.Add(new WallSegment { a = new Vector2(39.5f, 24.5f), b = new Vector2(37.6f, 22.9f), halfThick = 0.65f });
            wallSegments.Add(new WallSegment { a = new Vector2(33.4f, 19.4f), b = new Vector2(30.0f, 16.5f), halfThick = 0.65f });
            wallSegments.Add(new WallSegment { a = new Vector2(30.0f, 16.5f), b = new Vector2(24.5f, 18.3f), halfThick = 0.65f });
            wallSegments.Add(new WallSegment { a = new Vector2(20.5f, 19.7f), b = new Vector2(13.5f, 22.0f), halfThick = 0.65f });
            wallSegments.Add(new WallSegment { a = new Vector2( 2.8f, 25.0f), b = new Vector2( 2.0f, 30.2f), halfThick = 1.65f }); // Gerbang Barat EastTerrace tertutup aman

            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-31.2f, -20.8f), rx = 5.6f, ry = 2.8f }); // Hall Mid NW
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-27.2f, -39.2f), rx = 7.2f, ry = 2.9f }); // Hall SW
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(  9.5f, -34.2f), rx = 5.6f, ry = 3.0f }); // Hall SE
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-16.5f,  -5.8f), rx = 5.0f, ry = 2.5f }); // Oval Pavilion NW
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 19.5f, -15.8f), rx = 4.6f, ry = 2.1f }); // East Colonnade
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( -9.0f,  -2.2f), rx = 4.0f, ry = 2.2f }); // Forest NW
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 26.5f, -15.2f), rx = 7.4f, ry = 3.4f }); // Forest East
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-46.5f, -20.5f), rx = 2.4f, ry = 3.2f }); // MainW Houses Top
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-46.5f, -29.5f), rx = 2.4f, ry = 3.2f }); // MainW Houses Mid
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-39.5f, -39.2f), rx = 3.5f, ry = 2.4f }); // MainW/S Corner Houses
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-25.5f, -45.5f), rx = 6.2f, ry = 1.8f }); // MainS Houses SW
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( -5.5f, -46.8f), rx = 9.0f, ry = 1.8f }); // MainS Houses Mid
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 22.0f, -39.8f), rx = 7.5f, ry = 2.6f }); // MainSE Houses
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 22.0f,  24.8f), rx = 2.0f, ry = 1.4f }); // East Square Keep
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 24.5f,  32.6f), rx = 5.6f, ry = 1.6f }); // East NW Lawn Cottages
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 42.0f,  31.2f), rx = 5.0f, ry = 1.7f }); // East NE Lawn Cottages
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-43.2f,  25.2f), rx = 3.2f, ry = 3.2f }); // WestLower West Keeps
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-20.3f,  26.2f), rx = 2.2f, ry = 1.5f }); // WestLower East Chapel
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-31.5f,  48.0f), rx = 8.4f, ry = 2.2f }); // WestUpper Forest
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-43.5f,  42.6f), rx = 2.1f, ry = 1.4f }); // WestUpper Rotunda
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(-17.8f,  45.2f), rx = 4.2f, ry = 1.8f }); // WestUpper Village
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 24.0f,  69.6f), rx = 8.5f, ry = 2.2f }); // Summit Manors North
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 10.5f,  67.1f), rx = 3.0f, ry = 1.8f }); // Summit Manor NW
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 38.2f,  67.1f), rx = 3.0f, ry = 1.8f }); // Summit Manor NE
            staticObstacles.Add(new BlockedEllipse { center = new Vector2(  4.8f,  63.1f), rx = 2.6f, ry = 1.8f }); // Summit Manor W
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 40.5f,  61.0f), rx = 3.0f, ry = 1.8f }); // Summit Hall SE
            staticObstacles.Add(new BlockedEllipse { center = new Vector2( 10.5f,  59.5f), rx = 2.8f, ry = 1.6f }); // Summit Hall SW

            RebuildNavGraph();
        }

        private void RebuildNavGraph()
        {
            navNodes.Clear();
            navAdj.Clear();

            // Titik-titik jalan raya utama di seluruh 5 distrik benteng Townia (tersambung mulus tanpa tabrak tembok):
            Vector2[] pts =
            {
                new Vector2(-11.5f, -36.0f), // 0: Main Central Inside Arena (Altar depan selatan)
                new Vector2( -6.8f, -24.5f), // 1: Main Central Inside NE Stairs
                new Vector2( -3.8f, -18.5f), // 2: Main Central Plaza NE Outside
                new Vector2( -5.8f, -11.5f), // 3: Podium Left Stair Bottom
                new Vector2(  5.5f,  -2.8f), // 4: Podium Top Compass
                new Vector2( 11.0f, -15.0f), // 5: Podium Right Stair Bottom
                new Vector2( 18.2f,  13.5f), // 6: EastTerrace Lower Compass
                new Vector2( 22.5f,  19.0f), // 7: EastTerrace Square SW Steps
                new Vector2( 28.5f,  19.2f), // 8: EastTerrace Square Dome Front
                new Vector2( 36.2f,  21.2f), // 9: EastTerrace SE Road Gap
                new Vector2( 42.5f,  16.8f), // 10: EastTerrace Tavern Front
                new Vector2( 33.8f,  30.5f), // 11: EastTerrace NE Gate Road
                new Vector2(  8.5f,  22.5f), // 12: EastTerrace West Compass
                new Vector2(  5.2f,  25.2f), // 13: EastTerrace West Inner Gate Plaza
                new Vector2( -9.5f,  34.8f), // 14: Viaduct Junction Hub
                new Vector2(-15.5f,  29.5f), // 15: WestLower NE Gate
                new Vector2(-30.5f,  15.2f), // 16: WestLower Cathedral Front Promenade
                new Vector2(-38.5f,  15.5f), // 17: WestLower SW Gate Inside
                new Vector2(-38.5f,  -7.8f), // 18: MainPlaza NW Switchback Stair Bottom
                new Vector2(-36.5f, -15.5f), // 19: MainPlaza NW Road
                new Vector2(-28.8f, -26.0f), // 20: Main Central W Steps Outside
                new Vector2(-21.2f, -28.0f), // 21: Main Central W Steps Inside
                new Vector2(-17.5f,  38.5f), // 22: WestUpper SE Gate
                new Vector2(-32.0f,  39.0f), // 23: WestUpper Plaza Center
                new Vector2(-44.5f,  38.0f), // 24: WestUpper West Pad Front
                new Vector2(  9.4f,  53.0f), // 25: NorthSummit SW Bridge Gate
                new Vector2( 15.0f,  58.5f), // 26: NorthSummit Plaza SW
                new Vector2( 19.5f,  56.8f), // 27: NorthSummit Tower Gate Front West (inside SW plaza, clear of Twin Tower)
                new Vector2( 22.8f, -26.5f), // 28: MainPlaza East Terrace
                new Vector2( -4.0f, -43.0f), // 29: MainPlaza South Blvd (north of MainS houses)
                new Vector2( -7.8f,  -7.6f), // 30: Podium Left Stair Mid
                new Vector2( -2.8f,  -2.6f), // 31: Podium Left Stair Top
                new Vector2( 15.6f,  -8.0f), // 32: Podium Right Stair Mid
                new Vector2( 12.0f,  -2.5f), // 33: Podium Right Stair Top
                new Vector2(  8.8f,  -1.8f), // 34: Stair_MainToEast Bottom
                new Vector2(-43.2f,   0.0f), // 35: Stair_MainToWest Mid Landing Balcony
                new Vector2(-37.8f, -25.5f), // 36: MainPlaza West Road Mid (clears HallMid & MainW houses)
                new Vector2(-35.2f, -35.0f), // 37: MainPlaza SW Ave West (clear of HallSW & MainW houses)
                new Vector2( 13.2f, -40.2f), // 38: MainPlaza SE Blvd (clears HallSE & MainSE Houses)
                new Vector2( 31.8f,  27.8f), // 39: EastTerrace Square NE Gap
                new Vector2( 16.5f, -36.8f), // 40: MainPlaza SE Passage (between HallSE & MainSE Houses)
                new Vector2( 34.8f,  22.8f), // 41: EastTerrace Square East Lane (clears Dome & NE wall)
                new Vector2( -4.2f, -31.5f), // 42: Main Central Inside East Rim (mengelilingi Kubah Altar)
                new Vector2( 24.0f,  62.5f), // 43: NorthSummit Center Compass Arena
                new Vector2(-20.0f, -14.5f), // 44: MainPlaza NW Road North of HallMid
                new Vector2( 12.2f,  18.2f), // 45: EastTerrace West Compass South Bypass (clears Forge)
                new Vector2(-14.6f,  21.5f), // 46: WestLower East Promenade (clears Chapel)
                new Vector2( 19.0f,  60.5f), // 47: NorthSummit West Plaza Corridor (clears Twin Tower)
                new Vector2(-24.5f, -43.0f), // 48: MainPlaza South Rim Clear (between HallSW/Ring & MainS houses)
                new Vector2(-34.2f, -42.0f), // 49: MainPlaza SW Corner Turn (strictly inside WalkPoly & outside HallSW)
                new Vector2(-35.2f, -39.2f), // 50: MainPlaza SW Pass (between HallSW & Corner houses)
                new Vector2( 20.5f, -33.0f), // 51: MainPlaza East Central Ring Clear
                new Vector2(-39.6f,   7.2f), // 52: Stair_MainToWest Top Gate Threshold
                new Vector2( 14.6f,   7.4f), // 53: Stair_MainToEast Top Step
                new Vector2(-13.8f,  33.5f), // 54: WestLower NE Gate Arch
            };
            for (int i = 0; i < pts.Length; i++) { navNodes.Add(pts[i]); navAdj.Add(new List<int>()); }

            int[] edges =
            {
                0,42, 42,1, 0,21, 1,2, 2,3, 2,5, 2,44, 44,19, 2,28,
                3,30, 30,31, 31,4, 5,32, 32,33, 33,4, 4,34, 33,34, 34,53, 53,6,
                6,7, 6,45, 45,12, 7,8, 8,9, 8,41, 41,39, 39,11, 9,41, 9,10, 12,13, 14,54, 54,15, 14,22, 14,25,
                15,46, 46,16, 16,17, 17,52, 52,35, 35,18, 18,19, 19,36, 36,20, 20,21, 36,37, 37,50, 50,49, 49,48, 48,29, 29,38, 38,40, 40,51, 51,28,
                22,23, 23,24, 25,26, 26,27, 26,47, 27,47, 47,43
            };
            for (int i = 0; i < edges.Length; i += 2)
            {
                navAdj[edges[i]].Add(edges[i + 1]);
                navAdj[edges[i + 1]].Add(edges[i]);
            }
        }

        private void BuildWaypointPath(Vector2 start, Vector2 end, Queue<Vector2> outQueue)
        {
            outQueue.Clear();
            if (navNodes.Count == 0) { outQueue.Enqueue(end); return; }

            // Jika kedua titik dekat dan garis lurus bebas rintangan, langsung jalan lurus!
            if (Vector2.Distance(start, end) < 12f && IsSegmentWalkable(start, end, 0.75f))
            {
                outQueue.Enqueue(end);
                return;
            }

            int startNode = FindNearestNavNode(start);
            int endNode = FindNearestNavNode(end);
            if (startNode < 0 || endNode < 0) { outQueue.Enqueue(end); return; }

            int n = navNodes.Count;
            float[] dist = new float[n];
            int[] prev = new int[n];
            bool[] used = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[startNode] = 0f;

            for (int iter = 0; iter < n; iter++)
            {
                int u = -1; float best = float.MaxValue;
                for (int i = 0; i < n; i++) if (!used[i] && dist[i] < best) { best = dist[i]; u = i; }
                if (u < 0 || u == endNode) break;
                used[u] = true;
                foreach (int v in navAdj[u])
                {
                    float w = Vector2.Distance(navNodes[u], navNodes[v]);
                    if (dist[u] + w < dist[v]) { dist[v] = dist[u] + w; prev[v] = u; }
                }
            }

            var stack = new List<Vector2>();
            for (int cur = endNode; cur >= 0; cur = prev[cur]) stack.Add(navNodes[cur]);
            stack.Reverse();
            foreach (var p in stack)
            {
                if (Vector2.Distance(start, p) > 1.2f) outQueue.Enqueue(p);
            }
            outQueue.Enqueue(end);
        }

        private int FindNearestNavNode(Vector2 p)
        {
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < navNodes.Count; i++)
            {
                float d = (navNodes[i] - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private bool IsSegmentWalkable(Vector2 a, Vector2 b, float stepSize)
        {
            float d = Vector2.Distance(a, b);
            int steps = Mathf.Max(2, Mathf.CeilToInt(d / Mathf.Max(0.25f, stepSize)));
            for (int i = 1; i < steps; i++)
            {
                if (!IsPointWalkable(Vector2.Lerp(a, b, i / (float)steps))) return false;
            }
            return true;
        }

        private bool IsPointBlockedByObstacles(Vector2 p)
        {
            // 1. Parapet Cincin Tengah MainPlaza (-11.45, -30.50) — hanya terbuka di tangga NE & langkah Barat!
            float ringDx = (p.x + 11.45f) / 14.5f;
            float ringDy = (p.y + 30.50f) / 9.8f;
            float ringR = Mathf.Sqrt(ringDx * ringDx + ringDy * ringDy);
            if (ringR >= 0.90f && ringR <= 1.08f)
            {
                float ang = Mathf.Atan2(ringDy, ringDx);
                if (ang < 0f) ang += Mathf.PI * 2f;
                bool inNEGate = (ang >= 0.80f && ang <= 1.44f);
                bool inWestGate = (ang >= 2.46f && ang <= 3.04f);
                if (!inNEGate && !inWestGate) return true;
            }

            // 2. Tembok tebal & balustrade
            for (int i = 0; i < wallSegments.Count; i++)
            {
                var w = wallSegments[i];
                Vector2 ab = w.b - w.a;
                float l2 = ab.sqrMagnitude;
                float t = l2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - w.a, ab) / l2) : 0f;
                Vector2 proj = w.a + ab * t;
                if ((p - proj).sqrMagnitude <= w.halfThick * w.halfThick) return true;
            }

            // 3. Elips properti lingkungan & bangunan
            for (int i = 0; i < staticObstacles.Count; i++)
            {
                var o = staticObstacles[i];
                float dx = (p.x - o.center.x) / o.rx;
                float dy = (p.y - o.center.y) / o.ry;
                if (dx * dx + dy * dy <= 1f) return true;
            }
            for (int i = 0; i < dynamicSlotObstacles.Count; i++)
            {
                var o = dynamicSlotObstacles[i];
                float dx = (p.x - o.center.x) / o.rx;
                float dy = (p.y - o.center.y) / o.ry;
                if (dx * dx + dy * dy <= 1f) return true;
            }
            for (int i = 0; i < dynamicPropObstacles.Count; i++)
            {
                var o = dynamicPropObstacles[i];
                float dx = (p.x - o.center.x) / o.rx;
                float dy = (p.y - o.center.y) / o.ry;
                if (dx * dx + dy * dy <= 1f) return true;
            }
            return false;
        }

        private bool IsPointWalkable(Vector2 p)
        {
            if (IsPointBlockedByObstacles(p)) return false;

            for (int i = 0; i < walkPolygons.Count; i++)
            {
                var poly = walkPolygons[i].pts;
                bool inside = false;
                for (int a = 0, b = poly.Length - 1; a < poly.Length; b = a++)
                {
                    if (((poly[a].y > p.y) != (poly[b].y > p.y)) &&
                        (p.x < (poly[b].x - poly[a].x) * (p.y - poly[a].y) / ((poly[b].y - poly[a].y) + 1e-6f) + poly[a].x))
                        inside = !inside;
                }
                if (inside) return true;
            }
            for (int i = 0; i < walkCorridors.Count; i++)
            {
                var c = walkCorridors[i];
                Vector2 ab = c.b - c.a;
                float lenSq = ab.sqrMagnitude;
                float t = lenSq > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - c.a, ab) / lenSq) : 0f;
                Vector2 proj = c.a + ab * t;
                if ((p - proj).sqrMagnitude <= c.halfWidth * c.halfWidth) return true;
            }
            return false;
        }

        private void RebuildDynamicSlotObstacles()
        {
            dynamicSlotObstacles.Clear();
            foreach (var sv in slotVisuals)
            {
                var sd = sv.data;
                if (sd.building == BuildingType.None) continue;
                Vector2 ctr;
                float rx, ry;
                switch (sd.building)
                {
                    case BuildingType.TowerGate:      ctr = new Vector2(sd.posX, sd.posY + 2.8f); rx = 3.2f; ry = 1.8f; break;
                    case BuildingType.SummonShrine:   ctr = new Vector2(sd.posX, sd.posY + 2.8f); rx = 4.0f; ry = 2.0f; break;
                    case BuildingType.Barracks:       ctr = new Vector2(sd.posX, sd.posY + 4.8f); rx = 8.4f; ry = 3.4f; break;
                    case BuildingType.Forge:          ctr = new Vector2(sd.posX, sd.posY + 2.0f); rx = 2.4f; ry = 1.4f; break;
                    case BuildingType.TrainingGround: ctr = new Vector2(sd.posX, sd.posY + 2.4f); rx = 3.5f; ry = 1.8f; break;
                    case BuildingType.Tavern:         ctr = new Vector2(sd.posX, sd.posY + 3.2f); rx = 4.4f; ry = 2.2f; break;
                    default:                          ctr = new Vector2(sd.posX, sd.posY + 1.8f); rx = 2.8f; ry = 1.5f; break;
                }
                dynamicSlotObstacles.Add(new BlockedEllipse { center = ctr, rx = rx, ry = ry });
            }
        }

        private Vector2 ClampWalkableMove(Vector2 cur, Vector2 delta)
        {
            Vector2 cand = cur + delta;
            if (IsPointWalkable(cand)) return cand;

            // Coba geser mengikuti tepi kurva / koridor miring (±28°, ±56°) lalu X/Y agar tidak pernah nyangkut di pintu gerbang!
            float len = delta.magnitude;
            if (len > 0.0001f)
            {
                float baseAng = Mathf.Atan2(delta.y, delta.x);
                float[] offsets = { 0.48f, -0.48f, 0.92f, -0.92f, 1.25f, -1.25f };
                for (int i = 0; i < offsets.Length; i++)
                {
                    float a = baseAng + offsets[i];
                    float slideLen = len * (i < 2 ? 0.92f : 0.75f);
                    Vector2 slide = cur + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * slideLen;
                    if (IsPointWalkable(slide)) return slide;
                }
            }

            Vector2 candX = cur + new Vector2(delta.x, 0f);
            if (Mathf.Abs(delta.x) > 0.0001f && IsPointWalkable(candX)) return candX;
            Vector2 candY = cur + new Vector2(0f, delta.y);
            if (Mathf.Abs(delta.y) > 0.0001f && IsPointWalkable(candY)) return candY;
            return cur;
        }

        private float GetTargetScaleForBuilding(BuildingType b)
        {
            switch (b)
            {
                case BuildingType.TowerGate:      return 0.52f;
                case BuildingType.SummonShrine:   return 0.68f;
                case BuildingType.Barracks:       return 0.62f;
                case BuildingType.Forge:          return 0.46f;
                case BuildingType.TrainingGround: return 0.52f;
                case BuildingType.Tavern:         return 0.48f;
                default:                          return 0.72f;
            }
        }

        private void RefreshSlotVisuals()
        {
            foreach (var sv in slotVisuals)
            {
                var sd = sv.data;
                string path = PickMeUpCatalog.GetBuildingSpritePath(sd.building, sd.level, sd.plotLevel);
                Sprite spr = Resources.Load<Sprite>(path);
                sv.sr.sprite = spr;
                float sc = GetTargetScaleForBuilding(sd.building);
                sv.sr.transform.localScale = new Vector3(sc, sc, 1f);

                float halfH = spr != null ? spr.bounds.extents.y * sc : 0.4f;
                sv.sr.transform.localPosition = new Vector3(0f, halfH, 0f);
                int slotSort = GetTowniaSortingOrder(sd.posX, sd.posY);
                sv.sr.sortingOrder = slotSort;
                if (sv.highlightSr != null) sv.highlightSr.sortingOrder = slotSort - 12;
                if (sv.col != null && spr != null)
                {
                    Vector2 sz = spr.bounds.size * sc;
                    sv.col.size = new Vector2(Mathf.Max(3.2f, sz.x * 0.76f), Mathf.Max(2.4f, sz.y * 0.72f));
                    sv.col.offset = new Vector2(0f, halfH * 0.85f);
                }

                if (sd.building == BuildingType.None)
                    sv.labelTxt.text = $"[Slot Kosong Lv.{sd.plotLevel}]";
                else
                    sv.labelTxt.text = $"{PickMeUpCatalog.GetBuildingTitle(sd.building).Split(' ')[0]} Lv.{sd.level}";

                sv.labelTxt.transform.localPosition = new Vector3(0f, sd.building == BuildingType.TowerGate ? -0.58f : -0.22f, 0f);
                var mr = sv.labelTxt.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = slotSort + 15;
            }
            RebuildDynamicSlotObstacles();
            RebuildLifeProps();
            RebuildAmbientWorldLife();
            Physics2D.SyncTransforms();
        }

        private void RebuildAmbientWorldLife()
        {
            foliageSways.Clear();
            ambientBeacons.Clear();
            chimneyOrigins.Clear();

            Transform worldRoot = GameObject.Find("Townia_Root")?.transform;
            if (worldRoot == null) return;

            Transform compounds = worldRoot.Find("Townia_Compounds");
            if (compounds != null)
            {
                string[] groveNames = { "Forest_NorthWestGrove", "Forest_EastGarden", "Props_UpperWestForest", "Props_UpperWestBushA", "Props_SummitTrees" };
                int fi = 0;
                foreach (Transform comp in compounds)
                {
                    foreach (string gn in groveNames)
                    {
                        Transform g = comp.Find(gn);
                        if (g != null)
                        {
                            foliageSways.Add(new FoliageSway
                            {
                                tr = g,
                                phase = fi * 1.15f,
                                speed = 1.05f + (fi % 3) * 0.22f,
                                amp = 0.45f
                            });
                            fi++;
                        }
                    }
                }
            }

            if (ambientRoot == null)
            {
                Transform existing = worldRoot.Find("Townia_Ambience");
                if (existing != null) ambientRoot = existing;
                else
                {
                    var ago = new GameObject("Townia_Ambience");
                    ago.transform.SetParent(worldRoot, false);
                    ambientRoot = ago.transform;
                }
            }
            for (int i = ambientRoot.childCount - 1; i >= 0; i--)
                Destroy(ambientRoot.GetChild(i).gameObject);

            Sprite moteSpr = Resources.Load<Sprite>("Hub/Effects/fx_soft_mote") ?? GetOrBuildGlowSprite();
            foreach (var sv in slotVisuals)
            {
                var sd = sv.data;
                if (sd.building == BuildingType.Tavern)
                {
                    chimneyOrigins.Add(new Vector2(sd.posX - 0.96f, sd.posY + 2.65f));
                }
                else if (sd.building == BuildingType.Forge)
                {
                    chimneyOrigins.Add(new Vector2(sd.posX + 1.00f, sd.posY + 2.68f));
                    AddAmbientBeacon(moteSpr, new Vector2(sd.posX + 0.78f, sd.posY + 1.15f),
                        new Color(1f, 0.54f, 0.20f, 0.42f), 2.1f, 2.9f, GetTowniaSortingOrder(sd.posX, sd.posY) + 4, true);
                }
                else if (sd.building == BuildingType.SummonShrine)
                {
                    AddAmbientBeacon(moteSpr, new Vector2(sd.posX, sd.posY + 3.45f),
                        new Color(0.55f, 0.82f, 1f, 0.34f), 2.6f, 3.6f, GetTowniaSortingOrder(sd.posX, sd.posY) + 4, false);
                    AddAmbientBeacon(moteSpr, new Vector2(sd.posX, sd.posY + 1.30f),
                        new Color(0.45f, 0.78f, 1f, 0.24f), 4.0f, 5.2f, GetTowniaSortingOrder(sd.posX, sd.posY) + 2, false);
                }
                else if (sd.building == BuildingType.TowerGate)
                {
                    AddAmbientBeacon(moteSpr, new Vector2(sd.posX, sd.posY + 1.48f),
                        new Color(0.72f, 0.36f, 1f, 0.38f), 2.8f, 3.8f, GetTowniaSortingOrder(sd.posX, sd.posY) + 3, false);
                }
            }
        }

        private void AddAmbientBeacon(Sprite spr, Vector2 pos, Color col, float minSc, float maxSc, int sortOrder, bool isEmber)
        {
            if (ambientRoot == null || spr == null) return;
            var go = new GameObject(isEmber ? "ForgeEmberGlow" : "ArcaneBeacon");
            go.transform.SetParent(ambientRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = col;
            sr.sortingOrder = sortOrder;
            ambientBeacons.Add(new AmbientBeacon
            {
                tr = go.transform, sr = sr, phase = ambientBeacons.Count * 1.4f,
                baseCol = col, minScale = minSc, maxScale = maxSc, isEmber = isEmber
            });
        }

        private void RebuildRoamingHeroes()
        {
            Transform worldRoot = GameObject.Find("Townia_Root")?.transform;
            Transform heroesParent = worldRoot != null ? worldRoot.Find("Townia_Heroes") : null;
            if (heroesParent == null)
            {
                var hp = new GameObject("Townia_Heroes");
                if (worldRoot != null) hp.transform.SetParent(worldRoot, false);
                heroesParent = hp.transform;
            }

            // Simpan posisi Hero_Aether bila sudah ada di Scene View sebelum rebuild
            Vector3? sceneAetherPos = null;
            Transform preAether = heroesParent.Find("Hero_Aether");
            if (preAether != null) sceneAetherPos = preAether.position;

            for (int i = heroesParent.childCount - 1; i >= 0; i--)
                Destroy(heroesParent.GetChild(i).gameObject);
            roamingHeroes.Clear();
            manualAetherHero = null;

            int idx = 0;
            foreach (var h in PickMeUpSaveManager.Current.heroes)
            {
                if (!h.isAlive) continue;
                var anim = PickMeUpUIHelper.GetHeroAnimFrames(h.templateId);
                string goName = h.isAether ? "Hero_Aether" : ("TowniaHero_" + h.displayName);
                var go = new GameObject(goName);
                go.transform.SetParent(heroesParent, false);

                Vector3 start = (h.isAether && sceneAetherPos.HasValue)
                    ? sceneAetherPos.Value
                    : (h.isAether ? new Vector3(-6.00f, -20.50f, 0f) : (Vector3)PickSafePatrolPoint(idx, idx + 3));
                go.transform.position = start;

                bool isHubHero = PickMeUpCatalog.Templates.TryGetValue(h.templateId, out var t) && t.usesHubSheet;
                float sc = isHubHero ? 1.00f : 2.25f;

                var rh = new RoamingHero
                {
                    data = h, anim = anim, go = go,
                    waitTimer = UnityEngine.Random.Range(0.4f, 1.5f),
                    animTime = UnityEngine.Random.Range(0f, 4f),
                    pairCooldownTimer = UnityEngine.Random.Range(10f, 22f)
                };
                AttachHeroLifeVisuals(rh, h, anim, sc, isHubHero);

                if (h.isAether)
                {
                    manualAetherHero = rh;
                    if (rh.statusTxt != null) rh.statusTxt.text = $"{h.displayName} [Kendali Master]";
                }
                else
                {
                    DecideNextAutonomousActivity(rh, idx, idx * 17 + 5, true);
                }
                roamingHeroes.Add(rh);
                idx++;
            }
        }

        private Vector2 PickSafePatrolPoint(int heroIdx, int seed)
        {
            if (walkPolygons.Count > 0)
            {
                int dist = heroIdx <= 1 ? 0 : (Mathf.Abs(heroIdx + seed) % walkPolygons.Count);
                var p = walkPolygons[dist];
                float ang = (Mathf.Abs(seed) * 1.618f) % (Mathf.PI * 2f);
                float rr = 0.20f + (Mathf.Abs(seed * 37) % 100) / 100f * 0.52f;
                Vector2 pt = p.center + new Vector2(Mathf.Cos(ang) * p.patrolRx * rr, Mathf.Sin(ang) * p.patrolRy * rr);
                if (IsPointWalkable(pt)) return pt;
                return p.center;
            }
            return new Vector2(-6.00f, -20.50f);
        }

        private void BuildMasterHUD()
        {
            var cGo = new GameObject("MasterHub_Canvas");
            uiCanvas = cGo.AddComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.sortingOrder = 100;
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Top Resource & Command Strip
            var topBar = PickMeUpUIHelper.CreatePanel(cGo.transform, "TopMasterBar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -28f), new Vector2(0f, 56f),
                new Color(0.06f, 0.04f, 0.11f, 0.92f));
            PickMeUpUIHelper.CreateOutlineBorder(topBar, new Color(0.76f, 0.60f, 0.28f, 0.85f), new Vector2(1f, 1f));

            txtResGold   = MakeBarLabel(topBar.transform, -525f, 140f, new Color(1f, 0.85f, 0.35f, 1f));
            txtResSoul   = MakeBarLabel(topBar.transform, -375f, 160f, new Color(0.80f, 0.56f, 1f, 1f));
            txtResOre    = MakeBarLabel(topBar.transform, -220f, 140f, new Color(0.72f, 0.86f, 0.98f, 1f));
            txtResFloor  = MakeBarLabel(topBar.transform,  -55f, 175f, new Color(0.98f, 0.64f, 0.52f, 1f));
            txtResClues  = MakeBarLabel(topBar.transform,  115f, 165f, new Color(0.74f, 0.95f, 0.82f, 1f));

            var btnCam = PickMeUpUIHelper.CreateButton(topBar.transform, "BtnOverview", "Overview", new Vector2(265f, 0f), new Vector2(112f, 36f),
                new Color(0.18f, 0.52f, 0.58f, 1f), ToggleOverviewMode, 13f);
            txtCameraBtn = btnCam.GetComponentInChildren<TMP_Text>();
            PickMeUpUIHelper.CreateButton(topBar.transform, "BtnLayout", "Tata Layout", new Vector2(395f, 0f), new Vector2(120f, 36f),
                new Color(0.75f, 0.58f, 0.25f, 1f), () => ToggleRelocateMode(-1), 13f);
            PickMeUpUIHelper.CreateButton(topBar.transform, "BtnMenu", "Menu Utama", new Vector2(530f, 0f), new Vector2(125f, 36f),
                new Color(0.35f, 0.28f, 0.45f, 1f), () => { PickMeUpSaveManager.Save(); SceneManager.LoadScene("Main Menu"); }, 13f);

            // Bottom Quick Command Bar
            var botBar = PickMeUpUIHelper.CreatePanel(cGo.transform, "BottomActionBar",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(860f, 52f),
                new Color(0.06f, 0.04f, 0.11f, 0.92f));
            PickMeUpUIHelper.CreateOutlineBorder(botBar, new Color(0.76f, 0.60f, 0.28f, 0.85f), new Vector2(1f, 1f));

            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnTower",   "Menara Rift",   new Vector2(-325f, 0f), new Vector2(150f, 36f), new Color(0.85f, 0.28f, 0.38f, 1f), OpenTowerModal, 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnSummon",  "Altar Summon",  new Vector2(-162f, 0f), new Vector2(150f, 36f), new Color(0.58f, 0.30f, 0.88f, 1f), () => OpenSummonModal(), 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnBarracks","Barak & Party", new Vector2(   0f, 0f), new Vector2(150f, 36f), new Color(0.32f, 0.54f, 0.82f, 1f), () => OpenBarracksModal(false), 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnForge",   "Forge & Latih", new Vector2( 162f, 0f), new Vector2(150f, 36f), new Color(0.84f, 0.48f, 0.24f, 1f), OpenForgeTrainModal, 14f);
            PickMeUpUIHelper.CreateButton(botBar.transform, "BtnTavern",  "Tavern & Kisah",new Vector2( 325f, 0f), new Vector2(150f, 36f), new Color(0.38f, 0.66f, 0.46f, 1f), OpenTavernModal, 14f);

            // Relocate Instruction Banner
            relocateBannerGo = PickMeUpUIHelper.CreatePanel(cGo.transform, "RelocateBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -82f), new Vector2(680f, 38f),
                new Color(0.28f, 0.14f, 0.06f, 0.94f));
            PickMeUpUIHelper.CreateOutlineBorder(relocateBannerGo, new Color(1f, 0.78f, 0.26f, 1f), new Vector2(1.5f, 1.5f));
            txtLayoutBanner = PickMeUpUIHelper.CreateText(relocateBannerGo.transform, "TxtBanner",
                "MODE TATA LAYOUT AKTIF: Klik bangunan asal lalu klik slot tujuan untuk pindah/tukar. Klik 'Tata Layout' lagi untuk batal.",
                13.5f, new Color(1f, 0.92f, 0.66f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            relocateBannerGo.SetActive(false);

            // Live Doorway / Gate Prompt Pill di atas bar bawah
            interactPromptGo = PickMeUpUIHelper.CreatePanel(cGo.transform, "InteractPrompt",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(440f, 32f),
                new Color(0.05f, 0.12f, 0.18f, 0.92f));
            PickMeUpUIHelper.CreateOutlineBorder(interactPromptGo, new Color(0.28f, 0.88f, 0.90f, 0.95f), new Vector2(1.2f, 1.2f));
            txtInteractPrompt = PickMeUpUIHelper.CreateText(interactPromptGo.transform, "TxtPrompt",
                "", 13.5f, new Color(0.86f, 0.98f, 1f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            interactPromptGo.SetActive(false);

            // Reusable Modal Backdrop
            modalRoot = PickMeUpUIHelper.CreatePanel(cGo.transform, "ModalBackdrop",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.02f, 0.01f, 0.05f, 0.74f));
            var modalBtn = modalRoot.AddComponent<Button>();
            modalBtn.transition = Selectable.Transition.None;
            modalBtn.onClick.AddListener(() => { if (Time.time > summonAnimLockUntil) CloseModal(); });
            modalRoot.SetActive(false);

            BuildLivingTowniaWidgets(cGo.transform);
            RefreshResourceLabels();
        }

        private TMP_Text MakeBarLabel(Transform parent, float x, float w, Color col)
        {
            var go = new GameObject("Lbl");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(x, 0f);
            rt.sizeDelta = new Vector2(w, 40f);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (PickMeUpUIHelper.Font != null) tmp.font = PickMeUpUIHelper.Font;
            tmp.fontSize = 14f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = col;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void RefreshResourceLabels()
        {
            var st = PickMeUpSaveManager.Current;
            if (txtResGold  != null) txtResGold.text  = $"Gold: {st.gold}";
            if (txtResSoul  != null) txtResSoul.text  = $"Soul Stone: {st.soulStones}";
            if (txtResOre   != null) txtResOre.text   = $"Iron Ore: {st.ironOre}";
            if (txtResFloor != null) txtResFloor.text = $"Menara: Lt.{st.highestFloorCleared}/5";
            if (txtResClues != null) txtResClues.text = $"Jejak Elora: {st.eloraClues}/2";
        }

        private void Update()
        {
            if (StoryDialogueUI.Instance != null && StoryDialogueUI.Instance.IsPlaying) return;

            UpdateAmbientAndHeroes();
            UpdateCameraControl();
            HandleWorldClickAndHover();
        }

        private void ToggleOverviewMode()
        {
            PlaySfx(sfxClick, 0.5f, 1.05f);
            isOverviewMode = !isOverviewMode;
            if (isOverviewMode)
            {
                followAether = false;
                targetOrthoSize = 76.0f;
                freeCamTarget = new Vector3(-4.0f, 9.0f, -10f);
                if (txtCameraBtn != null) txtCameraBtn.text = "Ikuti Aether";
            }
            else
            {
                spectatedHero = null;
                followAether = true;
                targetOrthoSize = 10.5f;
                if (txtCameraBtn != null) txtCameraBtn.text = "Overview";
            }
        }

        private void UpdateCameraControl()
        {
            if (mainCam == null) return;
            bool uiBlocking = (modalRoot != null && modalRoot.activeSelf)
                || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());

            if (!uiBlocking)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    targetOrthoSize = Mathf.Clamp(targetOrthoSize - scroll * 24.0f, 5.5f, 86.0f);
                    isOverviewMode = targetOrthoSize > 38.0f;
                    if (txtCameraBtn != null) txtCameraBtn.text = isOverviewMode ? "Ikuti Aether" : "Overview";
                }

                if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
                {
                    isDraggingCam = true;
                    followAether = false;
                    spectatedHero = null;
                    dragMouseOrigin = Input.mousePosition;
                    dragCamOrigin = mainCam.transform.position;
                }
                if (Input.GetMouseButton(1) || Input.GetMouseButton(2))
                {
                    if (isDraggingCam)
                    {
                        Vector3 worldPerPx = (mainCam.orthographicSize * 2f) / Mathf.Max(1f, Screen.height) * Vector3.one;
                        Vector3 dMouse = Input.mousePosition - dragMouseOrigin;
                        freeCamTarget = dragCamOrigin - new Vector3(dMouse.x * worldPerPx.x, dMouse.y * worldPerPx.y, 0f);
                        freeCamTarget.x = Mathf.Clamp(freeCamTarget.x, -80f, 80f);
                        freeCamTarget.y = Mathf.Clamp(freeCamTarget.y, -68f, 80f);
                        freeCamTarget.z = -10f;
                    }
                }
                if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2))
                    isDraggingCam = false;
            }
            else
            {
                isDraggingCam = false;
            }

            if (spectatedHero != null && spectatedHero.go != null)
            {
                Vector3 sp = spectatedHero.go.transform.position;
                Vector2 ahead = spectatedHero.smoothVel * 0.16f;
                freeCamTarget = new Vector3(sp.x + ahead.x, sp.y + 0.65f + ahead.y, -10f);
            }
            else if (followAether && manualAetherHero != null && manualAetherHero.go != null)
            {
                Vector3 ap = manualAetherHero.go.transform.position;
                Vector2 ahead = aetherInAutonomousMode ? manualAetherHero.smoothVel * 0.16f : aetherSmoothVel * 0.12f;
                freeCamTarget = new Vector3(ap.x + ahead.x, ap.y + 0.65f + ahead.y, -10f);
            }

            mainCam.orthographicSize = Mathf.Lerp(mainCam.orthographicSize, targetOrthoSize, Mathf.Min(1f, Time.deltaTime * 6.5f));
            mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, freeCamTarget, Mathf.Min(1f, Time.deltaTime * 7.2f));
        }

        private void UpdateAmbientAndHeroes()
        {
            float dt = Time.deltaTime;
            float nowT = Time.time;
            for (int i = 0; i < moteStates.Count; i++)
            {
                var m = moteStates[i];
                if (m.tr == null) continue;
                m.tr.position += new Vector3(m.speedX * dt, Mathf.Sin(nowT * 1.15f + m.phase) * m.radius * dt, 0f);
                if (m.tr.position.x > 72f)
                    m.tr.position = new Vector3(-72f, UnityEngine.Random.Range(-65f, 75f), 0f);
                if (m.sr != null)
                {
                    Color c = m.sr.color;
                    c.a = m.baseAlpha * (0.65f + 0.35f * Mathf.Sin(nowT * 2.1f + m.phase));
                    m.sr.color = c;
                }
            }

            for (int i = 0; i < foliageSways.Count; i++)
            {
                var fl = foliageSways[i];
                if (fl.tr == null) continue;
                fl.tr.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(nowT * fl.speed + fl.phase) * fl.amp);
            }

            for (int i = 0; i < ambientBeacons.Count; i++)
            {
                var b = ambientBeacons[i];
                if (b.tr == null || b.sr == null) continue;
                float w = 0.5f + 0.5f * Mathf.Sin(nowT * (b.isEmber ? 5.2f : 1.9f) + b.phase);
                float sc = Mathf.Lerp(b.minScale, b.maxScale, w);
                b.tr.localScale = new Vector3(sc, sc, 1f);
                Color c = b.baseCol;
                c.a = b.baseCol.a * (0.65f + 0.45f * w);
                b.sr.color = c;
            }

            smokeSpawnCd -= dt;
            if (smokeSpawnCd <= 0f && chimneyOrigins.Count > 0)
            {
                smokeSpawnCd = 0.72f;
                for (int i = 0; i < chimneyOrigins.Count; i++)
                    StartCoroutine(ChimneySmokeRoutine(chimneyOrigins[i]));
            }

            UpdateLifeSystemGlobal(dt);

            int rIdx = 0;
            foreach (var rh in roamingHeroes)
            {
                rIdx++;
                if (rh.go == null) continue;
                if (rh == manualAetherHero)
                {
                    // Kontrol hybrid smooth: WASD dengan akselerasi/decelerasi luwes; diam >= 4s ikut hidup otonom di Townia!
                    bool canMove = (modalRoot == null || !modalRoot.activeSelf) && !isRelocating;
                    Vector2 mv = canMove ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
                    if (mv.sqrMagnitude > 0.01f)
                    {
                        OnManualAetherMoved();
                        mv.Normalize();
                        if (!followAether)
                        {
                            spectatedHero = null;
                            followAether = true;
                            if (isOverviewMode)
                            {
                                isOverviewMode = false;
                                targetOrthoSize = 10.5f;
                                if (txtCameraBtn != null) txtCameraBtn.text = "Overview";
                            }
                        }
                        aetherSmoothVel = Vector2.Lerp(aetherSmoothVel, mv * 8.4f, Mathf.Min(1f, dt * 13.5f));
                    }
                    else
                    {
                        aetherIdleSeconds += dt;
                        if (canMove && aetherIdleSeconds >= 4.0f)
                        {
                            aetherSmoothVel = Vector2.zero;
                            if (!aetherInAutonomousMode)
                            {
                                aetherInAutonomousMode = true;
                                DecideNextAutonomousActivity(rh, 0, UnityEngine.Random.Range(0, 999), false);
                            }
                            UpdateLivingHeroFrame(rh, 0, dt);
                            goto PostHeroManual;
                        }
                        aetherSmoothVel = Vector2.Lerp(aetherSmoothVel, Vector2.zero, Mathf.Min(1f, dt * 24.0f));
                        if (aetherSmoothVel.sqrMagnitude < 0.28f) aetherSmoothVel = Vector2.zero;
                    }

                    if (aetherSmoothVel.sqrMagnitude > 0.25f)
                    {
                        Vector2 curPos = rh.go.transform.position;
                        Vector2 next2D = ClampWalkableMove(curPos, aetherSmoothVel * dt);
                        float movedDist = Vector2.Distance(next2D, curPos);
                        rh.go.transform.position = new Vector3(next2D.x, next2D.y, 0f);
                        float actualSpd = dt > 0.0001f ? (movedDist / dt) : aetherSmoothVel.magnitude;
                        rh.animTime += dt * Mathf.Clamp(actualSpd / 7.5f, 0.35f, 1.15f);
                        int wf = Mathf.FloorToInt(rh.animTime * 8.2f) % 4;
                        Vector2 dirN = aetherSmoothVel.normalized;

                        // Histeresis diagonal agar transisi 4-arah terasa stabil saat menyusuri jembatan
                        bool isHorz = (aetherFacingDir == 1 || aetherFacingDir == 2)
                            ? (Mathf.Abs(dirN.x) * 1.18f >= Mathf.Abs(dirN.y))
                            : (Mathf.Abs(dirN.x) > Mathf.Abs(dirN.y) * 1.18f);

                        if (isHorz)
                        {
                            aetherFacingDir = dirN.x >= 0f ? 1 : 2;
                            rh.sr.sprite = rh.anim.rightWalk[wf] ?? rh.anim.downWalk[0];
                            rh.sr.flipX = (aetherFacingDir == 2);
                        }
                        else if (dirN.y > 0f)
                        {
                            aetherFacingDir = 3;
                            rh.sr.sprite = rh.anim.upWalk[wf] ?? rh.anim.downWalk[0];
                            rh.sr.flipX = false;
                        }
                        else
                        {
                            aetherFacingDir = 0;
                            rh.sr.sprite = rh.anim.downWalk[wf] ?? rh.anim.downWalk[0];
                            rh.sr.flipX = false;
                        }

                        // Langkah kaki bersih tanpa rotasi/goyang cardboard!
                        ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                        UpdateLivingHeroNeedsAndTimers(rh, dt);
                        UpdateHeroSortingAndLabels(rh);

                        aetherStepDustCd -= dt;
                        if (aetherStepDustCd <= 0f && actualSpd > 4.2f)
                        {
                            aetherStepDustCd = 0.24f;
                            SpawnStepDust(next2D);
                        }
                    }
                    else
                    {
                        aetherSmoothVel = Vector2.zero;
                        aetherAnimClock += dt;
                        UpdateLivingHeroNeedsAndTimers(rh, dt);
                        rh.sr.sprite = aetherFacingDir == 3 ? (rh.anim.upWalk[0] ?? rh.anim.downWalk[0])
                                     : (aetherFacingDir == 1 || aetherFacingDir == 2 ? (rh.anim.rightWalk[0] ?? rh.anim.downWalk[0])
                                     : rh.anim.downWalk[0]);
                        rh.sr.flipX = (aetherFacingDir == 2);
                        ApplyVisualPose(rh, 0f, 0f, 1f, 1f, 0f, 1f);
                        UpdateHeroSortingAndLabels(rh);
                    }

                PostHeroManual:
                    SlotVisual nearest = null; float nd = 1.0f;
                    Vector2 ap2 = rh.go.transform.position;
                    foreach (var sv in slotVisuals)
                    {
                        float rx = sv.col != null ? sv.col.size.x * 0.5f + 2.2f : 4.2f;
                        float ry = sv.col != null ? sv.col.size.y * 0.5f + 2.2f : 3.6f;
                        Vector2 ctr = sv.col != null ? (Vector2)sv.rootGo.transform.position + sv.col.offset : new Vector2(sv.data.posX, sv.data.posY + 1.2f);
                        float dNorm = Mathf.Pow((ap2.x - ctr.x) / rx, 2f) + Mathf.Pow((ap2.y - ctr.y) / ry, 2f);
                        if (dNorm < nd) { nd = dNorm; nearest = sv; }
                    }
                    nearbySlot = canMove ? nearest : null;

                    if (interactPromptGo != null && txtInteractPrompt != null)
                    {
                        if (nearbySlot != null)
                        {
                            string act = nearbySlot.data.building == BuildingType.None ? "Kelola" : "Masuk";
                            txtInteractPrompt.text = $"[E] {act}: {PickMeUpCatalog.GetBuildingTitle(nearbySlot.data.building)}";
                            interactPromptGo.SetActive(true);
                        }
                        else if (canMove && ap2.x < -36f && ap2.y >= -5.0f && ap2.y < 14.5f)
                        {
                            txtInteractPrompt.text = "Tangga Barat -> Benteng Katedral Barak";
                            interactPromptGo.SetActive(true);
                        }
                        else if (canMove && ap2.x >= 2f && ap2.x <= 18.5f && ap2.y >= -6.5f && ap2.y < 13.5f)
                        {
                            txtInteractPrompt.text = "Tangga Podium -> Pelataran Timur (Forge & Latih)";
                            interactPromptGo.SetActive(true);
                        }
                        else if (canMove && ap2.x >= -19.5f && ap2.x <= -4.5f && ap2.y >= 26.5f && ap2.y < 39.5f)
                        {
                            txtInteractPrompt.text = "Persimpangan Viaduk -> Barat Atas / Menara Puncak";
                            interactPromptGo.SetActive(true);
                        }
                        else if (canMove && ap2.x >= -10f && ap2.x <= 12.5f && ap2.y >= 34.5f && ap2.y < 54.0f)
                        {
                            txtInteractPrompt.text = "Jembatan Viaduk Puncak -> Benteng Menara Rift";
                            interactPromptGo.SetActive(true);
                        }
                        else
                        {
                            interactPromptGo.SetActive(false);
                        }
                    }

                    if (canMove && Input.GetKeyDown(KeyCode.E) && nearbySlot != null)
                        OnSlotClicked(nearbySlot.data);

                    UpdateHeroSortingAndLabels(rh);
                    continue;
                }

                UpdateLivingHeroFrame(rh, rIdx, dt);
            }
        }

        private void HandleWorldClickAndHover()
        {
            if (modalRoot != null && modalRoot.activeSelf) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector3 wp = mainCam.ScreenToWorldPoint(Input.mousePosition);
            Vector2 p2 = new Vector2(wp.x, wp.y);

            SlotVisual hovered = null;
            float bestD = float.MaxValue;
            foreach (var sv in slotVisuals)
            {
                if (sv.col != null && sv.col.OverlapPoint(p2))
                {
                    float d = Vector2.Distance(p2, (Vector2)sv.col.bounds.center);
                    if (d < bestD) { bestD = d; hovered = sv; }
                }
            }

            foreach (var sv in slotVisuals)
            {
                bool isSrc = isRelocating && sv.data.slotId == relocateSourceSlotId;
                bool isHov = sv == hovered;
                bool isNear = !isRelocating && sv == nearbySlot;
                if (isSrc)
                    sv.highlightSr.color = new Color(0.32f, 0.92f, 1f, 0.72f);
                else if (isRelocating && isHov)
                    sv.highlightSr.color = new Color(0.45f, 1f, 0.45f, 0.72f);
                else if (isHov)
                    sv.highlightSr.color = new Color(1f, 0.85f, 0.35f, 0.62f);
                else if (isNear)
                    sv.highlightSr.color = new Color(0.35f, 0.95f, 1f, 0.48f);
                else
                    sv.highlightSr.color = new Color(1f, 0.85f, 0.35f, isRelocating ? 0.22f : 0f);
            }

            if (Input.GetMouseButtonDown(0))
            {
                // Saat mode normal (bukan Tata Layout), prioritaskan klik langsung Hero di pulau meski dekat collider bangunan besar!
                if (!isRelocating)
                {
                    RoamingHero clickedHero = null;
                    int bestSort = int.MinValue;
                    float closestHeroDist = 1.45f;
                    foreach (var rh in roamingHeroes)
                    {
                        if (rh.go == null || rh.sr == null || !rh.sr.enabled) continue;
                        Vector2 hc = (Vector2)rh.go.transform.position + new Vector2(0f, 0.92f);
                        float dx = Mathf.Abs(p2.x - hc.x);
                        float dy = Mathf.Abs(p2.y - hc.y);
                        if (dx <= 0.88f && dy <= 1.18f)
                        {
                            float hd = dx + dy;
                            if (rh.sr.sortingOrder > bestSort || (rh.sr.sortingOrder == bestSort && hd < closestHeroDist))
                            {
                                bestSort = rh.sr.sortingOrder;
                                closestHeroDist = hd;
                                clickedHero = rh;
                            }
                        }
                    }
                    if (clickedHero != null)
                    {
                        PlaySfx(sfxClick, 0.55f, 1.05f);
                        OpenHeroInspector(clickedHero);
                        return;
                    }
                }

                if (hovered != null)
                {
                    OnSlotClicked(hovered.data);
                    return;
                }
            }
        }

        private void OnSlotClicked(IslandSlotData slot)
        {
            PlaySfx(sfxClick, 0.65f, 1.0f);
            if (isRelocating)
            {
                if (relocateSourceSlotId < 0)
                {
                    if (slot.building == BuildingType.None)
                    {
                        txtLayoutBanner.text = "Slot ini masih kosong! Pilih bangunan yang ingin dipindah, atau klik 'Tata Layout' untuk keluar.";
                        return;
                    }
                    relocateSourceSlotId = slot.slotId;
                    txtLayoutBanner.text = $"Memindah [{PickMeUpCatalog.GetBuildingTitle(slot.building)}] -> Klik slot mana pun untuk memindah atau bertukar posisi!";
                    return;
                }

                if (relocateSourceSlotId == slot.slotId)
                {
                    ToggleRelocateMode(-1);
                    return;
                }

                IslandSlotData src = PickMeUpSaveManager.Current.slots.Find(s => s.slotId == relocateSourceSlotId);
                if (src != null)
                {
                    BuildingType tb = src.building;
                    int tl = src.level;
                    src.building = slot.building;
                    src.level = slot.level;
                    slot.building = tb;
                    slot.level = tl;
                    PickMeUpSaveManager.Save();
                    RefreshSlotVisuals();
                    PlaySfx(sfxUpgrade, 0.65f, 1.15f);
                }
                ToggleRelocateMode(-1);
                return;
            }

            OpenSlotModal(slot.slotId);
        }

        private void ToggleRelocateMode(int startSlotId)
        {
            PlaySfx(sfxClick, 0.6f, 1f);
            if (startSlotId >= 0)
            {
                CloseModal();
                isRelocating = true;
                relocateSourceSlotId = startSlotId;
                var s = PickMeUpSaveManager.Current.slots.Find(x => x.slotId == startSlotId);
                string nm = s != null ? PickMeUpCatalog.GetBuildingTitle(s.building) : "Bangunan";
                txtLayoutBanner.text = $"Memindah [{nm}] -> Klik slot tujuan di pulau untuk menukar/memindah posisinya!";
                relocateBannerGo.SetActive(true);
                return;
            }

            isRelocating = !isRelocating;
            relocateSourceSlotId = -1;
            if (isRelocating) CloseModal();
            txtLayoutBanner.text = "MODE TATA LAYOUT: Klik bangunan asal lalu klik slot tujuan untuk pindah/tukar posisi!";
            relocateBannerGo.SetActive(isRelocating);
        }

        private void ClearModalContent(float width, float height, string title)
        {
            if (modalContent != null) Destroy(modalContent);
            modalRoot.SetActive(true);

            modalContent = PickMeUpUIHelper.CreatePanel(modalRoot.transform, "ModalWindow",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height),
                new Color(0.09f, 0.06f, 0.14f, 0.98f), true);
            // Tangkap klik di dalam modal supaya tidak menutup modal
            var blocker = modalContent.AddComponent<Button>();
            blocker.transition = Selectable.Transition.None;

            var hdr = PickMeUpUIHelper.CreateText(modalContent.transform, "Header", title, 21f, new Color(0.98f, 0.85f, 0.44f, 1f), TextAlignmentOptions.Top, FontStyles.Bold);
            var hrt = hdr.GetComponent<RectTransform>();
            hrt.offsetMin = new Vector2(20f, 0f);
            hrt.offsetMax = new Vector2(-50f, -18f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnCloseX", "X",
                new Vector2(width * 0.5f - 28f, height * 0.5f - 26f), new Vector2(36f, 32f),
                new Color(0.62f, 0.18f, 0.24f, 1f), CloseModal, 15f);
        }

        private void CloseModal()
        {
            PlaySfx(sfxClick, 0.5f, 0.9f);
            activeModalKind = "";
            if (modalContent != null) Destroy(modalContent);
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void OpenSlotModal(int slotId)
        {
            IslandSlotData sd = PickMeUpSaveManager.Current.slots.Find(s => s.slotId == slotId);
            if (sd == null) return;
            activeModalKind = "Slot";
            activeSlotModalId = slotId;

            ClearModalContent(640f, 440f, $"{sd.label} - {PickMeUpCatalog.GetBuildingTitle(sd.building)}");

            // Preview gambar bangunan
            var imgBox = PickMeUpUIHelper.CreatePanel(modalContent.transform, "PreviewBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-180f, 25f), new Vector2(210f, 210f),
                new Color(0.05f, 0.03f, 0.09f, 0.95f));
            PickMeUpUIHelper.CreateOutlineBorder(imgBox, new Color(0.6f, 0.48f, 0.25f, 0.8f), new Vector2(1.5f, 1.5f));
            var pImg = new GameObject("BuildingArt").AddComponent<Image>();
            pImg.transform.SetParent(imgBox.transform, false);
            var prt = pImg.GetComponent<RectTransform>();
            prt.sizeDelta = new Vector2(180f, 180f);
            pImg.preserveAspect = true;
            pImg.sprite = Resources.Load<Sprite>(PickMeUpCatalog.GetBuildingSpritePath(sd.building, sd.level, sd.plotLevel));

            var desc = PickMeUpUIHelper.CreateText(modalContent.transform, "Desc",
                PickMeUpCatalog.GetBuildingDesc(sd.building, sd.level), 15.5f, new Color(0.90f, 0.88f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
            var drt = desc.GetComponent<RectTransform>();
            drt.offsetMin = new Vector2(265f, 150f);
            drt.offsetMax = new Vector2(-28f, -68f);

            if (sd.building == BuildingType.None)
            {
                // Petak kosong -> Opsi bangun fasilitas baru atau upgrade estetika pondasi plot
                var lbl = PickMeUpUIHelper.CreateText(modalContent.transform, "BuildPrompt",
                    "Pilih fasilitas baru untuk dibangun di petak ini (Biaya: 200 Gold, 10 Ore):",
                    14.5f, new Color(0.95f, 0.82f, 0.48f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
                var lrt = lbl.GetComponent<RectTransform>();
                lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
                lrt.anchoredPosition = new Vector2(95f, -55f);
                lrt.sizeDelta = new Vector2(360f, 40f);

                BuildingType[] buildOpts = { BuildingType.Barracks, BuildingType.Forge, BuildingType.TrainingGround, BuildingType.Tavern };
                string[] shortLabels = { "Bangun Barak", "Bangun Forge", "Bangun Latihan", "Bangun Tavern" };
                for (int i = 0; i < buildOpts.Length; i++)
                {
                    BuildingType bType = buildOpts[i];
                    float bx = (i % 2 == 0) ? -115f : 115f;
                    float by = (i < 2) ? -125f : -174f;
                    PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnBuild_" + bType, shortLabels[i],
                        new Vector2(bx, by), new Vector2(210f, 38f), new Color(0.32f, 0.58f, 0.42f, 1f),
                        () => TryBuildOnSlot(sd, bType), 14f);
                }

                if (sd.plotLevel < 3)
                {
                    int pg = PickMeUpCatalog.GetUpgradeCostGold(BuildingType.None, sd.plotLevel);
                    int po = PickMeUpCatalog.GetUpgradeCostOre(BuildingType.None, sd.plotLevel);
                    PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnUpPlot", $"Upgrade Pondasi ({pg}G, {po} Ore)",
                        new Vector2(-180f, -150f), new Vector2(210f, 36f), new Color(0.65f, 0.48f, 0.22f, 1f),
                        () => TryUpgradeSlot(sd), 13f);
                }
            }
            else
            {
                // Aksi bangunan aktif
                PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnOpenFunc", "Buka Menu Fasilitas",
                    new Vector2(105f, -58f), new Vector2(280f, 42f), new Color(0.28f, 0.52f, 0.84f, 1f),
                    () => OpenFunctionalModalFor(sd.building), 15.5f);

                int cg = PickMeUpCatalog.GetUpgradeCostGold(sd.building, sd.level);
                int co = PickMeUpCatalog.GetUpgradeCostOre(sd.building, sd.level);
                string upLbl = sd.level >= 5 ? "Level Maksimal (Lv.5)" : $"Upgrade ke Lv.{sd.level + 1} ({cg}G, {co} Ore)";
                var upBtn = PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnUpgrade", upLbl,
                    new Vector2(105f, -110f), new Vector2(280f, 40f),
                    sd.level >= 5 ? new Color(0.35f, 0.35f, 0.40f, 0.8f) : new Color(0.82f, 0.54f, 0.18f, 1f),
                    () => TryUpgradeSlot(sd), 14f);
                upBtn.interactable = sd.level < 5;

                PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnMoveSlot", "Pindah / Tukar Lokasi",
                    new Vector2(105f, -162f), new Vector2(280f, 38f), new Color(0.45f, 0.34f, 0.65f, 1f),
                    () => ToggleRelocateMode(sd.slotId), 14f);
            }
        }

        private void TryBuildOnSlot(IslandSlotData sd, BuildingType bType)
        {
            var st = PickMeUpSaveManager.Current;
            if (st.gold < 200 || st.ironOre < 10)
            {
                PlaySfx(sfxClick, 0.4f, 0.7f);
                return;
            }
            st.gold -= 200;
            st.ironOre -= 10;
            sd.building = bType;
            sd.level = 1;
            PickMeUpSaveManager.Save();
            RefreshSlotVisuals();
            RefreshResourceLabels();
            PlaySfx(sfxUpgrade, 0.8f, 1.05f);
            OpenSlotModal(sd.slotId);
        }

        private void TryUpgradeSlot(IslandSlotData sd)
        {
            var st = PickMeUpSaveManager.Current;
            int curLvl = sd.building == BuildingType.None ? sd.plotLevel : sd.level;
            if ((sd.building == BuildingType.None && curLvl >= 3) || curLvl >= 5) return;

            int cg = PickMeUpCatalog.GetUpgradeCostGold(sd.building, curLvl);
            int co = PickMeUpCatalog.GetUpgradeCostOre(sd.building, curLvl);
            if (st.gold < cg || st.ironOre < co)
            {
                PlaySfx(sfxClick, 0.4f, 0.65f);
                return;
            }

            st.gold -= cg;
            st.ironOre -= co;
            if (sd.building == BuildingType.None) sd.plotLevel++;
            else sd.level++;

            PickMeUpSaveManager.Save();
            RefreshSlotVisuals();
            RefreshResourceLabels();
            PlaySfx(sfxUpgrade, 0.85f, 1.18f);
            OpenSlotModal(sd.slotId);
        }

        private void OpenFunctionalModalFor(BuildingType b)
        {
            switch (b)
            {
                case BuildingType.TowerGate:      OpenTowerModal(); break;
                case BuildingType.SummonShrine:   OpenSummonModal(); break;
                case BuildingType.Barracks:       OpenBarracksModal(false); break;
                case BuildingType.Forge:          OpenForgeTrainModal(); break;
                case BuildingType.TrainingGround: OpenForgeTrainModal(); break;
                case BuildingType.Tavern:         OpenTavernModal(); break;
            }
        }

        private void OpenSummonModal(HeroInstanceData justSummoned = null, bool wasDuplicateBoost = false)
        {
            activeModalKind = "Summon";
            var st = PickMeUpSaveManager.Current;
            int shrineLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.SummonShrine));
            int cap = PickMeUpSaveManager.GetBarracksCapacity();
            int alive = PickMeUpSaveManager.AliveHeroCount();

            ClearModalContent(660f, 470f, $"Altar Summon Dimensi (Lv.{shrineLvl}) - Barak {alive}/{cap}");

            var rates = PickMeUpUIHelper.CreateText(modalContent.transform, "Rates",
                $"Biaya Summon: 100 Soul Stone  |  Bonus Rate Altar: +{shrineLvl * 8}% Peluang 3*-4*  |  Soul Stone kamu: {st.soulStones}",
                14f, new Color(0.84f, 0.78f, 0.96f, 1f), TextAlignmentOptions.Top);
            rates.GetComponent<RectTransform>().offsetMax = new Vector2(0f, -64f);

            if (justSummoned != null)
            {
                var card = PickMeUpUIHelper.CreatePanel(modalContent.transform, "SummonCard",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(560f, 240f),
                    new Color(0.14f, 0.09f, 0.22f, 0.98f));
                PickMeUpUIHelper.CreateOutlineBorder(card, new Color(0.95f, 0.80f, 0.35f, 1f), new Vector2(2f, 2f));

                var tpl = PickMeUpCatalog.Templates[justSummoned.templateId];
                var portImg = new GameObject("Portrait").AddComponent<Image>();
                portImg.transform.SetParent(card.transform, false);
                var prt = portImg.GetComponent<RectTransform>();
                prt.anchoredPosition = new Vector2(-180f, 0f);
                prt.sizeDelta = new Vector2(150f, 200f);
                portImg.preserveAspect = true;
                portImg.sprite = Resources.Load<Sprite>(tpl.portraitRes);

                PickMeUpUIHelper.CreateStarRow(card.transform, new Vector2(45f, 80f), justSummoned.rarity, 4, 22f);

                string tag = wasDuplicateBoost ? " [RESONANSI +1 LEVEL!]" : " [REKRUT BARU!]";
                var nmTxt = PickMeUpUIHelper.CreateText(card.transform, "HeroName", justSummoned.displayName + tag,
                    19f, tpl.nameColor, TextAlignmentOptions.Left, FontStyles.Bold);
                var nrt = nmTxt.GetComponent<RectTransform>();
                nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
                nrt.anchoredPosition = new Vector2(75f, 44f);
                nrt.sizeDelta = new Vector2(330f, 34f);

                var stTxt = PickMeUpUIHelper.CreateText(card.transform, "HeroStats",
                    $"{justSummoned.role}  |  Lv.{justSummoned.level}\nHP: {justSummoned.EffectiveMaxHp}   ATK: {justSummoned.EffectiveAtk}   DEF: {justSummoned.EffectiveDef}\n\n\"{tpl.introQuote}\"",
                    14f, new Color(0.92f, 0.90f, 0.96f, 1f), TextAlignmentOptions.TopLeft);
                var srt = stTxt.GetComponent<RectTransform>();
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2(75f, -35f);
                srt.sizeDelta = new Vector2(330f, 130f);
            }
            else
            {
                var shrineArt = new GameObject("ShrineArt").AddComponent<Image>();
                shrineArt.transform.SetParent(modalContent.transform, false);
                shrineArt.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
                shrineArt.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 210f);
                shrineArt.preserveAspect = true;
                shrineArt.sprite = Resources.Load<Sprite>("Hub/Env/TowniaV3/townia_v3_bldg_glass_dome");
            }

            bool canSummon = st.soulStones >= 100 && (alive < cap || alive >= cap);
            var sumBtn = PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnDoSummon",
                st.soulStones >= 100 ? "Panggil Hero dari Celah (100 Soul Stone)" : "Soul Stone Tidak Cukup (Butuh 100)",
                new Vector2(0f, -172f), new Vector2(360f, 44f),
                canSummon ? new Color(0.62f, 0.28f, 0.92f, 1f) : new Color(0.32f, 0.28f, 0.38f, 0.8f),
                DoSummonHero, 15.5f);
            sumBtn.interactable = st.soulStones >= 100;
        }

        private void DoSummonHero()
        {
            var st = PickMeUpSaveManager.Current;
            if (st.soulStones < 100) return;

            st.soulStones -= 100;
            int shrineLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.SummonShrine));

            // Weighted gacha ala Pick Me Up!
            float roll = UnityEngine.Random.value;
            float fourStarChance = 0.20f + (shrineLvl - 1) * 0.08f;
            float threeStarChance = 0.30f;

            string chosenTpl;
            if (roll < fourStarChance)
            {
                string[] ssr = { "scout_jenna", "spear_velkist", "cleric_lyse" };
                // Prioritaskan hero 4* yang belum dimiliki!
                var unowned = new List<string>();
                foreach (var id in ssr)
                    if (!st.heroes.Exists(h => h.isAlive && h.templateId == id)) unowned.Add(id);
                chosenTpl = unowned.Count > 0 ? unowned[UnityEngine.Random.Range(0, unowned.Count)] : ssr[UnityEngine.Random.Range(0, ssr.Length)];
            }
            else if (roll < fourStarChance + threeStarChance)
            {
                chosenTpl = "shield_bram";
            }
            else
            {
                string[] low = { "town_spear", "town_shield", "town_scholar" };
                chosenTpl = low[UnityEngine.Random.Range(0, low.Length)];
            }

            // Jika sudah punya hero unik ini yang masih hidup -> Resonansi (+1 Lv & bonus EXP); jika barak penuh -> juga Resonansi / ganti fodder
            HeroInstanceData existing = st.heroes.Find(h => h.isAlive && h.templateId == chosenTpl && h.rarity >= 3);
            HeroInstanceData resultHero;
            bool wasDup = false;
            if (existing != null)
            {
                existing.level++;
                resultHero = existing;
                wasDup = true;
            }
            else if (PickMeUpSaveManager.AliveHeroCount() >= PickMeUpSaveManager.GetBarracksCapacity())
            {
                // Barak penuh -> Resonansi acak hero hidup
                var party = PickMeUpSaveManager.GetPartyHeroes();
                resultHero = party[UnityEngine.Random.Range(0, party.Count)];
                resultHero.level++;
                wasDup = true;
            }
            else
            {
                resultHero = PickMeUpSaveManager.InstantiateHero(chosenTpl);
                int curParty = PickMeUpSaveManager.GetPartyHeroes().Count;
                if (curParty < 4) resultHero.inParty = true;
                st.heroes.Add(resultHero);
            }

            PickMeUpSaveManager.Save();
            RefreshResourceLabels();
            RebuildRoamingHeroes();
            PlaySfx(sfxSummon, 0.85f, resultHero.rarity >= 4 ? 1.15f : 0.95f);
            OpenSummonModal(resultHero, wasDup);
        }

        private void OpenBarracksModal(bool memorialTab)
        {
            activeModalKind = "Barracks";
            memorialTabActive = memorialTab;
            var st = PickMeUpSaveManager.Current;
            int cap = PickMeUpSaveManager.GetBarracksCapacity();
            int partyCount = PickMeUpSaveManager.GetPartyHeroes().Count;

            ClearModalContent(780f, 520f, $"Barak Pulau ({PickMeUpSaveManager.AliveHeroCount()}/{cap} Hero)  |  Party Aktif: {partyCount}/4");

            PickMeUpUIHelper.CreateButton(modalContent.transform, "TabAlive", $"Hero Hidup ({PickMeUpSaveManager.AliveHeroCount()})",
                new Vector2(-120f, 192f), new Vector2(180f, 34f),
                !memorialTab ? new Color(0.32f, 0.56f, 0.86f, 1f) : new Color(0.22f, 0.20f, 0.28f, 1f),
                () => OpenBarracksModal(false), 14f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "TabFallen", $"Monumen Gugur ({st.fallenMemorial.Count})",
                new Vector2(120f, 192f), new Vector2(200f, 34f),
                memorialTab ? new Color(0.58f, 0.22f, 0.28f, 1f) : new Color(0.22f, 0.20f, 0.28f, 1f),
                () => OpenBarracksModal(true), 14f);

            if (!memorialTab)
            {
                var aliveList = st.heroes.FindAll(h => h.isAlive);
                int show = Mathf.Min(aliveList.Count, 8);
                for (int i = 0; i < show; i++)
                {
                    var h = aliveList[i];
                    var tpl = PickMeUpCatalog.Templates[h.templateId];
                    float rowY = 142f - i * 47f;

                    var row = PickMeUpUIHelper.CreatePanel(modalContent.transform, "HRow_" + i,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, rowY), new Vector2(710f, 43f),
                        h.inParty ? new Color(0.14f, 0.16f, 0.28f, 0.96f) : new Color(0.10f, 0.08f, 0.16f, 0.92f));
                    PickMeUpUIHelper.CreateOutlineBorder(row, h.inParty ? new Color(0.95f, 0.78f, 0.34f, 0.9f) : new Color(0.38f, 0.32f, 0.48f, 0.7f), new Vector2(1f, 1f));

                    var img = new GameObject("Thumb").AddComponent<Image>();
                    img.transform.SetParent(row.transform, false);
                    img.GetComponent<RectTransform>().anchoredPosition = new Vector2(-325f, 0f);
                    img.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 38f);
                    img.preserveAspect = true;
                    img.sprite = Resources.Load<Sprite>(tpl.portraitRes);

                    PickMeUpUIHelper.CreateStarRow(row.transform, new Vector2(-248f, 11f), h.rarity, 4, 11f);
                    var infoTxt = PickMeUpUIHelper.CreateText(row.transform, "Info",
                        $"{h.displayName} ({h.role}) Lv.{h.level}  |  {h.GetConditionSummary()}\nHP:{h.EffectiveMaxHp} ATK:{h.EffectiveAtk} DEF:{h.EffectiveDef} | Wpn+{h.weaponTier} Arm+{h.armorTier}",
                        12.2f, Color.white, TextAlignmentOptions.Left);
                    var irt = infoTxt.GetComponent<RectTransform>();
                    irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = new Vector2(-5f, -1f);
                    irt.sizeDelta = new Vector2(455f, 38f);

                    string btnLbl = h.isAether ? "Komandan" : (h.inParty ? "Di Party [Lepas]" : "Cadangan [Masuk]");
                    Color btnCol = h.isAether ? new Color(0.45f, 0.45f, 0.52f, 0.8f) : (h.inParty ? new Color(0.75f, 0.45f, 0.22f, 1f) : new Color(0.28f, 0.60f, 0.42f, 1f));
                    var ptBtn = PickMeUpUIHelper.CreateButton(row.transform, "BtnParty", btnLbl,
                        new Vector2(272f, 0f), new Vector2(138f, 32f), btnCol, () => ToggleHeroParty(h), 12f);
                    ptBtn.interactable = !h.isAether;
                }
            }
            else
            {
                if (st.fallenMemorial.Count == 0)
                {
                    PickMeUpUIHelper.CreateText(modalContent.transform, "EmptyMem",
                        "Belum ada rekan yang gugur di Menara.\nJaga nyawa mereka dengan upgrade Forge & Arena Latihan sebelum naik lantai!",
                        16f, new Color(0.84f, 0.82f, 0.90f, 1f));
                }
                else
                {
                    int show = Mathf.Min(st.fallenMemorial.Count, 5);
                    for (int i = 0; i < show; i++)
                    {
                        var f = st.fallenMemorial[st.fallenMemorial.Count - 1 - i];
                        var row = PickMeUpUIHelper.CreatePanel(modalContent.transform, "MRow_" + i,
                            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 115f - i * 64f), new Vector2(680f, 54f),
                            new Color(0.14f, 0.08f, 0.10f, 0.95f));
                        PickMeUpUIHelper.CreateText(row.transform, "FallTxt",
                            $"[Gugur di Lantai {f.floorNumber}] {f.heroName} ({f.rarity}*)  -  \"{f.farewellNote}\"",
                            14f, new Color(0.95f, 0.72f, 0.76f, 1f));
                    }
                }
            }
        }

        private void ToggleHeroParty(HeroInstanceData h)
        {
            if (h.isAether) return;
            if (h.inParty)
            {
                h.inParty = false;
            }
            else
            {
                if (PickMeUpSaveManager.GetPartyHeroes().Count >= 4) return;
                h.inParty = true;
            }
            PickMeUpSaveManager.Save();
            PlaySfx(sfxClick, 0.6f, 1.05f);
            OpenBarracksModal(false);
        }

        private void OpenForgeTrainModal()
        {
            activeModalKind = "ForgeTrain";
            var st = PickMeUpSaveManager.Current;
            var alive = st.heroes.FindAll(h => h.isAlive);
            if (alive.Count == 0) return;
            selectedHeroIndexInModal = Mathf.Clamp(selectedHeroIndexInModal, 0, alive.Count - 1);
            HeroInstanceData h = alive[selectedHeroIndexInModal];
            var tpl = PickMeUpCatalog.Templates[h.templateId];

            int forgeLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.Forge));
            int trainLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.TrainingGround));

            ClearModalContent(760f, 500f, $"Forge (Lv.{forgeLvl}) & Arena Latihan (Lv.{trainLvl})");

            // Tab selector hero di kiri
            for (int i = 0; i < Mathf.Min(alive.Count, 6); i++)
            {
                int capIdx = i;
                var hh = alive[i];
                PickMeUpUIHelper.CreateButton(modalContent.transform, "HSel_" + i, $"{hh.displayName} (Lv.{hh.level})",
                    new Vector2(-248f, 145f - i * 48f), new Vector2(188f, 38f),
                    i == selectedHeroIndexInModal ? new Color(0.75f, 0.56f, 0.22f, 1f) : new Color(0.22f, 0.20f, 0.30f, 1f),
                    () => { selectedHeroIndexInModal = capIdx; OpenForgeTrainModal(); }, 13.5f);
            }

            // Detail hero terpilih di kanan
            var card = PickMeUpUIHelper.CreatePanel(modalContent.transform, "HeroDetail",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, 15f), new Vector2(465f, 325f),
                new Color(0.11f, 0.08f, 0.17f, 0.96f));
            PickMeUpUIHelper.CreateOutlineBorder(card, new Color(0.66f, 0.54f, 0.28f, 0.85f), new Vector2(1.5f, 1.5f));

            var pImg = new GameObject("Port").AddComponent<Image>();
            pImg.transform.SetParent(card.transform, false);
            pImg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-155f, 70f);
            pImg.GetComponent<RectTransform>().sizeDelta = new Vector2(115f, 150f);
            pImg.preserveAspect = true;
            pImg.sprite = Resources.Load<Sprite>(tpl.portraitRes);

            var statTxt = PickMeUpUIHelper.CreateText(card.transform, "Stats",
                $"{h.displayName}  |  Lv.{h.level} (EXP {h.exp}/{h.level * 100})\n{h.role}\n\nMax HP: {h.EffectiveMaxHp}\nATK: {h.EffectiveAtk}  (Senjata +{h.weaponTier}/{forgeLvl})\nDEF: {h.EffectiveDef}  (Armor +{h.armorTier}/{forgeLvl})",
                14.5f, Color.white, TextAlignmentOptions.TopLeft);
            var srt = statTxt.GetComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(65f, 65f);
            srt.sizeDelta = new Vector2(280f, 155f);

            int wCostG = 120 + h.weaponTier * 95;
            int wCostO = 6 + h.weaponTier * 6;
            bool canW = h.weaponTier < forgeLvl && st.gold >= wCostG && st.ironOre >= wCostO;
            var btnW = PickMeUpUIHelper.CreateButton(card.transform, "BtnForgeW",
                h.weaponTier >= forgeLvl ? $"Senjata Maks (Upgrade Forge Lv.{forgeLvl + 1})" : $"Tempa Senjata +{h.weaponTier + 1} ({wCostG}G, {wCostO} Ore)",
                new Vector2(0f, -35f), new Vector2(420f, 38f),
                canW ? new Color(0.84f, 0.44f, 0.18f, 1f) : new Color(0.32f, 0.30f, 0.36f, 0.8f),
                () => {
                    if (h.weaponTier < forgeLvl && st.gold >= wCostG && st.ironOre >= wCostO)
                    {
                        st.gold -= wCostG; st.ironOre -= wCostO; h.weaponTier++;
                        PickMeUpSaveManager.Save(); RefreshResourceLabels(); PlaySfx(sfxUpgrade, 0.8f, 1.1f); OpenForgeTrainModal();
                    }
                }, 13.5f);
            btnW.interactable = h.weaponTier < forgeLvl;

            int aCostG = 110 + h.armorTier * 90;
            int aCostO = 6 + h.armorTier * 6;
            bool canA = h.armorTier < forgeLvl && st.gold >= aCostG && st.ironOre >= aCostO;
            var btnA = PickMeUpUIHelper.CreateButton(card.transform, "BtnForgeA",
                h.armorTier >= forgeLvl ? $"Armor Maks (Upgrade Forge Lv.{forgeLvl + 1})" : $"Tempa Armor +{h.armorTier + 1} ({aCostG}G, {aCostO} Ore)",
                new Vector2(0f, -80f), new Vector2(420f, 38f),
                canA ? new Color(0.28f, 0.56f, 0.78f, 1f) : new Color(0.32f, 0.30f, 0.36f, 0.8f),
                () => {
                    if (h.armorTier < forgeLvl && st.gold >= aCostG && st.ironOre >= aCostO)
                    {
                        st.gold -= aCostG; st.ironOre -= aCostO; h.armorTier++;
                        PickMeUpSaveManager.Save(); RefreshResourceLabels(); PlaySfx(sfxUpgrade, 0.8f, 0.95f); OpenForgeTrainModal();
                    }
                }, 13.5f);
            btnA.interactable = h.armorTier < forgeLvl;

            int tCostG = Mathf.Max(45, 90 - (trainLvl - 1) * 10);
            int gainExp = 55 + trainLvl * 15;
            PickMeUpUIHelper.CreateButton(card.transform, "BtnTrain",
                $"Latihan Sparring (+{gainExp} EXP | Biaya: {tCostG} Gold)",
                new Vector2(0f, -128f), new Vector2(420f, 40f),
                st.gold >= tCostG ? new Color(0.32f, 0.65f, 0.42f, 1f) : new Color(0.32f, 0.30f, 0.36f, 0.8f),
                () => {
                    if (st.gold >= tCostG)
                    {
                        st.gold -= tCostG;
                        h.exp += gainExp;
                        while (h.exp >= h.level * 100) { h.exp -= h.level * 100; h.level++; }
                        PickMeUpSaveManager.Save(); RefreshResourceLabels(); PlaySfx(sfxHorn, 0.75f, 1.15f); OpenForgeTrainModal();
                    }
                }, 14f);
        }

        private void OpenTavernModal()
        {
            activeModalKind = "Tavern";
            int tavLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.Tavern));
            ClearModalContent(640f, 410f, $"Tavern & Aula Pulau (Lv.{tavLvl})");

            var tImg = new GameObject("TavernArt").AddComponent<Image>();
            tImg.transform.SetParent(modalContent.transform, false);
            tImg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-175f, 20f);
            tImg.GetComponent<RectTransform>().sizeDelta = new Vector2(210f, 200f);
            tImg.preserveAspect = true;
            tImg.sprite = Resources.Load<Sprite>("Hub/Env/TowniaV3/townia_v3_tavern_village");

            var txt = PickMeUpUIHelper.CreateText(modalContent.transform, "TavDesc",
                "Di sini para hero beristirahat sejenak, berbagi cerita dunia asal mereka, dan meredam ketakutan sebelum mendaki lantai menara berikutnya.",
                15f, new Color(0.92f, 0.90f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
            var rt = txt.GetComponent<RectTransform>();
            rt.offsetMin = new Vector2(265f, 160f);
            rt.offsetMax = new Vector2(-28f, -72f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnCampTalk", "Dengarkan Obrolan Party Sekarang",
                new Vector2(105f, -55f), new Vector2(290f, 44f), new Color(0.36f, 0.64f, 0.45f, 1f),
                () => { CloseModal(); StartCoroutine(PlayCampBanterRoutine()); }, 14.5f);

            PickMeUpUIHelper.CreateButton(modalContent.transform, "BtnRest", "Istirahatkan Semua Hero (Pulih 100%)",
                new Vector2(105f, -112f), new Vector2(290f, 40f), new Color(0.55f, 0.45f, 0.25f, 1f),
                () => {
                    foreach (var hh in PickMeUpSaveManager.Current.heroes)
                    {
                        hh.fatigue = 0; hh.energy = 100f; hh.hunger = 0f; hh.mood = 100f;
                        hh.currentThought = "Baru saja beristirahat nyaman di Tavern!";
                    }
                    PickMeUpSaveManager.LogTownEvent("Master mentraktir istirahat penuh semua hero di Tavern!");
                    PickMeUpSaveManager.Save(); PlaySfx(sfxClick, 0.6f, 1.1f); CloseModal();
                }, 14f);
        }

        private void OpenTowerModal()
        {
            activeModalKind = "Tower";
            var st = PickMeUpSaveManager.Current;
            int maxUnlocked = Mathf.Clamp(st.highestFloorCleared + 1, 1, PickMeUpCatalog.Floors.Length);
            st.selectedFloor = Mathf.Clamp(st.selectedFloor, 1, maxUnlocked);
            FloorConfig fc = PickMeUpCatalog.GetFloor(st.selectedFloor);

            ClearModalContent(760f, 510f, "Gerbang Menara Rift - Pilih Lantai Ekspedisi");

            for (int i = 0; i < PickMeUpCatalog.Floors.Length; i++)
            {
                FloorConfig f = PickMeUpCatalog.Floors[i];
                bool unlocked = f.floorNumber <= maxUnlocked;
                bool selected = f.floorNumber == st.selectedFloor;
                var btn = PickMeUpUIHelper.CreateButton(modalContent.transform, "FlBtn_" + f.floorNumber,
                    unlocked ? $"Lantai {f.floorNumber}{(f.hasGolemBoss ? " [BOSS]" : "")}" : $"Lantai {f.floorNumber} [Terkunci]",
                    new Vector2(-240f, 140f - i * 56f), new Vector2(200f, 44f),
                    selected ? new Color(0.84f, 0.28f, 0.36f, 1f) : (unlocked ? new Color(0.28f, 0.22f, 0.36f, 1f) : new Color(0.16f, 0.14f, 0.20f, 0.7f)),
                    () => { st.selectedFloor = f.floorNumber; OpenTowerModal(); }, 14.5f);
                btn.interactable = unlocked;
            }

            var detail = PickMeUpUIHelper.CreatePanel(modalContent.transform, "FloorDetail",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(105f, 15f), new Vector2(465f, 330f),
                new Color(0.12f, 0.07f, 0.16f, 0.96f));
            PickMeUpUIHelper.CreateOutlineBorder(detail, new Color(0.82f, 0.34f, 0.44f, 0.9f), new Vector2(1.5f, 1.5f));

            var party = PickMeUpSaveManager.GetPartyHeroes();
            string pNames = "";
            foreach (var ph in party) pNames += $"{ph.displayName} (Lv.{ph.level}), ";
            if (pNames.Length > 2) pNames = pNames.Substring(0, pNames.Length - 2);

            string info = $"{fc.title}\n\n{fc.subtitle}\n\nAncaman: {fc.goblinCount} Goblin, {fc.hobgoblinCount} Hobgoblin"
                        + (fc.hasGolemBoss ? ", 1x BOSS Stone Golem" : "")
                        + $"\nJebakan Duri: {fc.spikeTrapCount}\nHadiah: {fc.rewardGold} Gold  |  {fc.rewardSoulStones} Soul Stone  |  {fc.rewardIronOre} Ore"
                        + $"\n\nParty ({party.Count}/4): {pNames}\n[PERINGATAN: Rekan yang HP=0 di Menara gugur PERMANEN!]";

            var dTxt = PickMeUpUIHelper.CreateText(detail.transform, "FlInfo", info, 14.5f, Color.white, TextAlignmentOptions.TopLeft);
            var drt = dTxt.GetComponent<RectTransform>();
            drt.offsetMin = new Vector2(18f, 65f);
            drt.offsetMax = new Vector2(-18f, -18f);

            PickMeUpUIHelper.CreateButton(detail.transform, "BtnDeploy", "BERANGKAT KE LANTAI " + fc.floorNumber,
                new Vector2(0f, -125f), new Vector2(360f, 44f), new Color(0.86f, 0.24f, 0.34f, 1f),
                () => {
                    PickMeUpSaveManager.Save();
                    PlaySfx(sfxSummon, 0.8f, 0.85f);
                    SceneManager.LoadScene("Tower_Floor");
                }, 16f);
        }

        private IEnumerator CheckAftermathAndIntroRoutine()
        {
            var st = PickMeUpSaveManager.Current;
            var ui = StoryDialogueUI.EnsureInstance();

            if (!st.triggeredStoryIds.Contains("hub_intro"))
            {
                st.triggeredStoryIds.Add("hub_intro");
                PickMeUpSaveManager.Save();
                yield return new WaitForSeconds(0.45f);
                yield return ui.PlayDialogueSequence(new[]
                {
                    new StoryDialogueUI.DialogueLine("Suara Sistem", "[Inisialisasi Benteng Townia selesai. Selamat datang kembali ke papan kendali, Master.]", null, "Townia", new Color(0.76f, 0.62f, 1f, 1f), voicePitch: 0.92f),
                    new StoryDialogueUI.DialogueLine("Aether", "Reruntuhan istana tadi... dan pulau melayang Townia ini. Jika menara di gerbang utara benar-benar terhubung ke markas Raja Iblis, kami butuh arahanmu, Master!", "Stage1/aether_pixel_portrait", "Townia", new Color(0.84f, 0.88f, 0.98f, 1f), voicePitch: 0.92f),
                    new StoryDialogueUI.DialogueLine("Garin", "A-aku cuma penjaga gerbang bintang satu... Master, tolong perkuat Forge atau panggil rekan lain di Altar sebelum menyuruh kami masuk ke Lantai 1 ya!", "Story/Childhood/Town/npc_guard_spear_down_0", "Townia", new Color(0.82f, 0.84f, 0.88f, 1f), voicePitch: 1.04f)
                });
                yield break;
            }

            // Reaksi setelah kalah/kemenangan dengan rekan gugur permanen!
            if (st.pendingDeadHeroNames != null && st.pendingDeadHeroNames.Count > 0)
            {
                string lostNames = string.Join(", ", st.pendingDeadHeroNames);
                int lastFl = st.lastRunFloor;
                st.pendingDeadHeroNames.Clear();
                st.lastRunFloor = 0;
                PickMeUpSaveManager.Save();
                yield return new WaitForSeconds(0.4f);

                yield return ui.PlayDialogueSequence(new[]
                {
                    new StoryDialogueUI.DialogueLine("Aether", $"Lantai {lastFl} menelan nyawa {lostNames}... Tidak ada kebangkitan di menara ini. Kami tidak boleh lengah lagi, Master.", "Stage1/aether_pixel_portrait", "Monumen Townia", new Color(0.86f, 0.84f, 0.94f, 1f), voicePitch: 0.86f),
                    new StoryDialogueUI.DialogueLine("Suara Sistem", "[Catatan Kematian tersimpan di Monumen Barak Townia. Tingkatkan Senjata di Forge sebelum mengirim tim mendaki lagi, Master.]", null, "Sistem", new Color(0.76f, 0.62f, 1f, 1f), voicePitch: 0.92f)
                });
            }
            else if (st.lastRunVictory && st.lastRunFloor >= 4 && !st.triggeredStoryIds.Contains("clue_floor_" + st.lastRunFloor))
            {
                int fl = st.lastRunFloor;
                st.triggeredStoryIds.Add("clue_floor_" + fl);
                st.eloraClues = Mathf.Min(2, st.eloraClues + 1);
                st.lastRunFloor = 0;
                PickMeUpSaveManager.Save();
                RefreshResourceLabels();
                yield return new WaitForSeconds(0.4f);

                yield return ui.PlayDialogueSequence(new[]
                {
                    new StoryDialogueUI.DialogueLine("Aether", fl == 4
                        ? "Kristal dari Stone Golem itu memancarkan sihir ungu yang sama dengan malam penyerangan istana... Elora benar-benar dibawa jauh ke atas menara ini!"
                        : "Gerbang puncak lantai 5 terbuka! Suara Elora terasa semakin dekat di balik kabut... Aku pasti menjemputmu, Elora!",
                        "Stage1/aether_pixel_portrait", "Pulau Terapung", new Color(0.86f, 0.92f, 1f, 1f), voicePitch: 0.94f)
                });
            }
        }

        private IEnumerator TalkToHeroRoutine(HeroInstanceData h)
        {
            var ui = StoryDialogueUI.EnsureInstance();
            var tpl = PickMeUpCatalog.Templates[h.templateId];
            yield return ui.PlayDialogueSequence(new[]
            {
                new StoryDialogueUI.DialogueLine(h.displayName, $"{tpl.introQuote} (Lv.{h.level} | Wpn+{h.weaponTier} Arm+{h.armorTier} | Kill: {h.kills})", tpl.portraitRes, "Pulau Terapung", tpl.nameColor, voicePitch: 1.0f)
            });
        }

        private IEnumerator PlayCampBanterRoutine()
        {
            var ui = StoryDialogueUI.EnsureInstance();
            var party = PickMeUpSaveManager.GetPartyHeroes();
            var lines = new List<StoryDialogueUI.DialogueLine>();

            lines.Add(new StoryDialogueUI.DialogueLine("Aether", "Bagaimana keadaan kalian setelah latihan hari ini? Master terus mengamati kesiapan kita dari atas.", "Stage1/aether_pixel_portrait", "Tavern Pulau", new Color(0.84f, 0.88f, 0.98f, 1f), voicePitch: 0.92f));
            foreach (var h in party)
            {
                if (h.isAether) continue;
                var tpl = PickMeUpCatalog.Templates[h.templateId];
                string msg = h.templateId == "scout_jenna" ? "Busur dan belatiku siap. Asal tidak ada yang bertindak ceroboh, kita bisa pulang hidup-hidup."
                           : h.templateId == "spear_velkist" ? "Lebih banyak latihan, lebih sedikit bicara. Lantai berikutnya menunggu ujung tombakku."
                           : h.templateId == "shield_bram" ? "Jangan lupa mampir ke Pandai Besi ya, Master! Perisai penyok tidak bisa menahan pukulan Hobgoblin."
                           : h.templateId == "cleric_lyse" ? "Cahaya doaku siap menopang formasi kita. Berjanjilah kita semua pulang bersama."
                           : tpl.introQuote;
                lines.Add(new StoryDialogueUI.DialogueLine(h.displayName, msg, tpl.portraitRes, "Tavern Pulau", tpl.nameColor, voicePitch: 1.02f));
            }
            yield return ui.PlayDialogueSequence(lines.ToArray());
        }

        private Sprite GetOrBuildGlowSprite()
        {
            Sprite pre = Resources.Load<Sprite>("Story/Childhood/Env/radial_glow_48");
            if (pre != null) return pre;
            const int sz = 48;
            var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            for (int x = 0; x < sz; x++)
            {
                float d = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 48f);
        }
    }
}
