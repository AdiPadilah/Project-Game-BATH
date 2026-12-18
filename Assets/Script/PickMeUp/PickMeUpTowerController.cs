using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PickMeUp
{
    public class PickMeUpTowerController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInit()
        {
            Scene s = SceneManager.GetActiveScene();
            if (s.name == "Tower_Floor" && FindFirstObjectByType<PickMeUpTowerController>() == null)
                new GameObject("PickMeUpTowerController").AddComponent<PickMeUpTowerController>();

            SceneManager.sceneLoaded += (scene, mode) =>
            {
                if (scene.name == "Tower_Floor" && FindFirstObjectByType<PickMeUpTowerController>() == null)
                    new GameObject("PickMeUpTowerController").AddComponent<PickMeUpTowerController>();
            };
        }

        private class AllyActor
        {
            public HeroInstanceData data;
            public HeroAnimFrames anim;
            public GameObject go;
            public SpriteRenderer sr;
            public int hp, maxHp, atk, def;
            public bool alive = true;
            public Vector2 facing = Vector2.right;
            public float atkCd = 0f;
            public float skillCd = 0f;
            public float atkLock = 0f;
            public float hurtFlash = 0f;
            public float animT = 0f;
            public int killsGained = 0;

            // HUD ref
            public Image hpFill;
            public TMP_Text hpTxt;
            public TMP_Text deadStamp;
        }

        private class MonsterActor
        {
            public string kind; // "goblin", "hobgoblin", "golem"
            public GameObject go;
            public SpriteRenderer sr;
            public int hp, maxHp, atk;
            public float speed, atkRange, atkInterval;
            public float scale;
            public bool isBoss;
            public bool alive = true;

            public float atkCd = 0.5f;
            public float windupTimer = 0f;
            public float slamCycle = 0f;
            public float hurtTimer = 0f;
            public float animT = 0f;
            public bool isWindingUp = false;
            public bool isSlamming = false;
            public Vector2 slamTarget;
            public GameObject warnRingGo;

            public Sprite sprIdle, sprWindup, sprAttack, sprHurt, sprDie;
            public Sprite[] sprWalk;
        }

        private class Projectile
        {
            public GameObject go;
            public Vector2 dir;
            public float speed;
            public int dmg;
            public float life;
            public AllyActor owner;
        }

        private class TrapCell
        {
            public Vector2 pos;
            public SpriteRenderer sr;
            public Sprite openSpr, grateSpr;
            public float phaseOffset;
            public bool active;
            public float hitCooldown;
        }

        private Camera mainCam;
        private AudioSource sfxSource, bgmSource;
        private AudioClip sfxSwing, sfxHit, sfxHeal, sfxSlam, sfxDeath, sfxVictory;

        private FloorConfig floor;
        private TowerTacticMode tacticMode = TowerTacticMode.Aggressive;
        private readonly List<AllyActor> allies = new List<AllyActor>();
        private readonly List<MonsterActor> monsters = new List<MonsterActor>();
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private readonly List<TrapCell> traps = new List<TrapCell>();

        private AllyActor leaderAether;
        private MonsterActor bossActor;
        private float arenaMinX = -7.6f, arenaMaxX = 7.6f, arenaMinY = -4.6f, arenaMaxY = 4.0f;
        private bool battleEnded = false;
        private float screenShake = 0f;
        private int totalEnemiesAtStart = 0;

        // UI refs
        private Canvas uiCanvas;
        private TMP_Text txtObjective, txtTacticStatus, txtSkillCd;
        private GameObject bossBarRoot, resultModalRoot;
        private Image bossHpFill;
        private TMP_Text txtBossName;
        private Button[] tacticButtons = new Button[3];

        private void Start()
        {
            PickMeUpSaveManager.LoadOrCreate();
            floor = PickMeUpCatalog.GetFloor(PickMeUpSaveManager.Current.selectedFloor);
            SetupCameraAndAudio();
            BuildDungeonMap();
            SpawnParty();
            SpawnEnemiesForFloor();
            BuildTowerHUD();
            StartCoroutine(FloorIntroBannerRoutine());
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
            mainCam.orthographicSize = 4.8f;
            mainCam.backgroundColor = new Color(0.04f, 0.03f, 0.08f, 1f);
            mainCam.transform.position = new Vector3(0f, 0f, -10f);

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            sfxSource = gameObject.AddComponent<AudioSource>();
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true; bgmSource.volume = 0.30f;

            sfxSwing   = Resources.Load<AudioClip>("PlayerAudio/player_slash")   ?? Resources.Load<AudioClip>("Audio/sfx_door_chime");
            sfxHit     = Resources.Load<AudioClip>("PlayerAudio/enemy_hit")      ?? Resources.Load<AudioClip>("Audio/sfx_anvil_clang");
            sfxHeal    = Resources.Load<AudioClip>("Audio/star_3")                 ?? Resources.Load<AudioClip>("Audio/sfx_door_chime");
            sfxSlam    = Resources.Load<AudioClip>("Audio/sfx_magic_rift")         ?? Resources.Load<AudioClip>("Audio/sfx_anvil_clang");
            sfxDeath   = Resources.Load<AudioClip>("Audio/sfx_magic_rift");
            sfxVictory = Resources.Load<AudioClip>("Audio/star_3");

            AudioClip bgm = Resources.Load<AudioClip>("PlayerAudio/bgm_dark_ambient_loop") ?? Resources.Load<AudioClip>("Audio/bgm_town_market");
            if (bgm != null) { bgmSource.clip = bgm; bgmSource.Play(); }
        }

        private void PlaySfx(AudioClip c, float v = 0.65f, float p = 1f)
        {
            if (sfxSource != null && c != null) { sfxSource.pitch = p; sfxSource.PlayOneShot(c, v); }
        }

        private void BuildDungeonMap()
        {
            var existingMap = GameObject.Find("TowerDungeon_Map");
            Transform root = existingMap != null ? existingMap.transform : new GameObject("TowerDungeon_Map").transform;

            Sprite slateClean   = Resources.Load<Sprite>("Tower/Tiles/tile_slate_clean");
            Sprite slateCrack   = Resources.Load<Sprite>("Tower/Tiles/tile_slate_cracked");
            Sprite slateRubble  = Resources.Load<Sprite>("Tower/Tiles/tile_slate_rubble");
            Sprite slateGrate   = Resources.Load<Sprite>("Tower/Tiles/tile_slate_grate");
            Sprite ruinCarved   = Resources.Load<Sprite>("Tower/Tiles/tile_ruin_carved");
            Sprite ruinMoss1    = Resources.Load<Sprite>("Tower/Tiles/tile_ruin_moss_1");
            Sprite ruinMoss2    = Resources.Load<Sprite>("Tower/Tiles/tile_ruin_moss_2");
            Sprite ruinMedal    = Resources.Load<Sprite>("Tower/Tiles/tile_ruin_medallion");
            Sprite runeCrack    = Resources.Load<Sprite>("Tower/Tiles/tile_rune_crack");
            Sprite runeCircle   = Resources.Load<Sprite>("Tower/Tiles/tile_rune_circle");
            Sprite runeCross    = Resources.Load<Sprite>("Tower/Tiles/tile_rune_cross");
            Sprite runeSigils   = Resources.Load<Sprite>("Tower/Tiles/tile_rune_sigils");
            Sprite wallH        = Resources.Load<Sprite>("Tower/Tiles/wall_brick_h");
            Sprite wallCorner   = Resources.Load<Sprite>("Tower/Tiles/wall_brick_corner");
            Sprite spikeOpen    = Resources.Load<Sprite>("Tower/Tiles/trap_spikes_open");
            Sprite spikeGrate   = Resources.Load<Sprite>("Tower/Tiles/trap_spikes_grate");

            Transform tilesGroup = root.Find("Dungeon_FloorTiles");
            if (tilesGroup != null && tilesGroup.childCount > 0)
            {
                // Hormati tile yang sudah dibangun di Hierarchy Scene View; sesuaikan tema lantai aktif
                foreach (Transform ch in tilesGroup)
                {
                    var sr = ch.GetComponent<SpriteRenderer>();
                    if (sr == null) continue;
                    string[] parts = ch.name.Split('_');
                    if (parts.Length == 3 && int.TryParse(parts[1], out int gx) && int.TryParse(parts[2], out int gy))
                    {
                        bool isWall = (gy == 5 || gy == -5 || gx == -9 || gx == 8);
                        if (!isWall)
                            sr.sprite = PickThemeTileSprite(gx, gy, slateClean, slateCrack, slateRubble, slateGrate, ruinCarved, ruinMoss1, ruinMoss2, ruinMedal, runeCrack, runeCircle, runeCross, runeSigils);
                    }
                }
            }
            else
            {
                tilesGroup = new GameObject("Dungeon_FloorTiles").transform;
                tilesGroup.SetParent(root, false);
                for (int gx = -9; gx <= 8; gx++)
                {
                    for (int gy = -5; gy <= 5; gy++)
                    {
                        bool isNorthWall = (gy == 5);
                        bool isSouthWall = (gy == -5);
                        bool isSideWall  = (gx == -9 || gx == 8);

                        var tg = new GameObject($"Tile_{gx}_{gy}");
                        tg.transform.SetParent(tilesGroup, false);
                        tg.transform.position = new Vector3(gx + 0.5f, gy + 0.5f, 0f);
                        var sr = tg.AddComponent<SpriteRenderer>();

                        if (isNorthWall || isSouthWall || isSideWall)
                        {
                            sr.sprite = (isSideWall && (isNorthWall || isSouthWall)) ? wallCorner : wallH;
                            sr.sortingOrder = isSouthWall ? 120 : -350;
                        }
                        else
                        {
                            sr.sortingOrder = -420;
                            sr.sprite = PickThemeTileSprite(gx, gy, slateClean, slateCrack, slateRubble, slateGrate, ruinCarved, ruinMoss1, ruinMoss2, ruinMedal, runeCrack, runeCircle, runeCross, runeSigils);
                        }
                    }
                }
            }

            // Bind jebakan duri dari Scene Hierarchy (jika ada) dan tambah bila lantai tinggi butuh lebih banyak
            Transform trapsGroup = root.Find("Dungeon_Traps");
            if (trapsGroup == null)
            {
                trapsGroup = new GameObject("Dungeon_Traps").transform;
                trapsGroup.SetParent(root, false);
            }

            int idxTrap = 0;
            foreach (Transform ch in trapsGroup)
            {
                var tsr = ch.GetComponent<SpriteRenderer>() ?? ch.gameObject.AddComponent<SpriteRenderer>();
                tsr.sprite = spikeGrate;
                tsr.sortingOrder = -390;
                traps.Add(new TrapCell
                {
                    pos = ch.position, sr = tsr, openSpr = spikeOpen, grateSpr = spikeGrate, phaseOffset = idxTrap * 1.15f
                });
                idxTrap++;
            }

            for (int ti = idxTrap; ti < floor.spikeTrapCount; ti++)
            {
                float tx = UnityEngine.Random.Range(-1.5f, 5.5f);
                float ty = UnityEngine.Random.Range(-3.2f, 2.8f);
                var trGo = new GameObject("SpikeTrap_" + ti);
                trGo.transform.SetParent(trapsGroup, false);
                trGo.transform.position = new Vector3(Mathf.Floor(tx) + 0.5f, Mathf.Floor(ty) + 0.5f, 0f);
                var tsr = trGo.AddComponent<SpriteRenderer>();
                tsr.sprite = spikeGrate;
                tsr.sortingOrder = -390;
                traps.Add(new TrapCell
                {
                    pos = trGo.transform.position, sr = tsr, openSpr = spikeOpen, grateSpr = spikeGrate, phaseOffset = ti * 1.15f
                });
            }
        }

        private Sprite PickThemeTileSprite(int gx, int gy,
            Sprite slateClean, Sprite slateCrack, Sprite slateRubble, Sprite slateGrate,
            Sprite ruinCarved, Sprite ruinMoss1, Sprite ruinMoss2, Sprite ruinMedal,
            Sprite runeCrack, Sprite runeCircle, Sprite runeCross, Sprite runeSigils)
        {
            bool centerArea = Mathf.Abs(gx + 0.5f) < 2.2f && Mathf.Abs(gy + 0.5f) < 2.2f;
            int h = Mathf.Abs(gx * 73856093 ^ gy * 19349663) % 100;
            if (floor.tileTheme == "slate")
                return (h < 50) ? slateClean : (h < 80 ? slateCrack : (h < 93 ? slateRubble : slateGrate));
            if (floor.tileTheme == "ruin")
            {
                if (centerArea && gx == 0 && gy == 0) return ruinMedal;
                return (h < 35) ? ruinCarved : (h < 68 ? ruinMoss1 : (h < 90 ? ruinMoss2 : slateCrack));
            }
            if (gx == 0 && gy == 0) return runeCircle;
            if ((gx == 0 || gy == 0) && Mathf.Abs(gx) <= 2 && Mathf.Abs(gy) <= 2) return runeCross;
            return (h < 28) ? runeCrack : (h < 45 ? runeSigils : (h < 75 ? slateClean : slateCrack));
        }

        private void SpawnParty()
        {
            var root = new GameObject("TowerParty").transform;
            var partyData = PickMeUpSaveManager.GetPartyHeroes();
            Vector2[] offsets = { new Vector2(-5.5f, 0f), new Vector2(-6.5f, 1.3f), new Vector2(-6.5f, -1.3f), new Vector2(-4.4f, 0.9f) };

            Transform spawnGroup = GameObject.Find("TowerDungeon_Map")?.transform.Find("Party_SpawnPoints");
            if (spawnGroup != null)
            {
                for (int si = 0; si < 4; si++)
                {
                    Transform sp = spawnGroup.Find("Spawn_Party_" + si);
                    if (sp != null)
                    {
                        offsets[si] = sp.position;
                        sp.gameObject.SetActive(false); // sembunyikan marker preview Editor saat Play!
                    }
                }
            }

            for (int i = 0; i < partyData.Count && i < 4; i++)
            {
                HeroInstanceData hd = partyData[i];
                var anim = PickMeUpUIHelper.GetHeroAnimFrames(hd.templateId);
                var go = new GameObject("Ally_" + hd.displayName);
                go.transform.SetParent(root, false);
                go.transform.position = offsets[i];

                var tpl = PickMeUpCatalog.Templates[hd.templateId];
                float sc = tpl.usesHubSheet ? 0.45f : 1.15f;
                go.transform.localScale = new Vector3(sc, sc, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = anim.rightWalk[0] ?? anim.downWalk[0];

                int friendBonusAtk = 0, friendBonusDef = 0;
                foreach (var other in partyData)
                {
                    if (other != hd && hd.GetRelationAffinity(other.uid) >= 40)
                    {
                        friendBonusAtk += 4;
                        friendBonusDef += 2;
                        break;
                    }
                }

                var actor = new AllyActor
                {
                    data = hd, anim = anim, go = go, sr = sr,
                    maxHp = hd.EffectiveMaxHp, hp = hd.EffectiveMaxHp,
                    atk = hd.EffectiveAtk + friendBonusAtk, def = hd.EffectiveDef + friendBonusDef
                };
                allies.Add(actor);
                if (hd.isAether || leaderAether == null) leaderAether = actor;
            }
        }

        private void SpawnEnemiesForFloor()
        {
            var root = new GameObject("TowerMonsters").transform;

            Sprite gobIdle = Resources.Load<Sprite>("Tower/Monsters/goblin_idle");
            Sprite[] gobWalk = {
                Resources.Load<Sprite>("Tower/Monsters/goblin_walk_0"),
                Resources.Load<Sprite>("Tower/Monsters/goblin_walk_1"),
                Resources.Load<Sprite>("Tower/Monsters/goblin_walk_2")
            };
            Sprite gobWind = Resources.Load<Sprite>("Tower/Monsters/goblin_windup");
            Sprite gobAtk  = Resources.Load<Sprite>("Tower/Monsters/goblin_slash");
            Sprite gobHurt = Resources.Load<Sprite>("Tower/Monsters/goblin_hurt");
            Sprite gobDie  = Resources.Load<Sprite>("Tower/Monsters/goblin_die");

            Sprite hobIdle = Resources.Load<Sprite>("Tower/Monsters/hobgoblin_idle");
            Sprite[] hobWalk = {
                Resources.Load<Sprite>("Tower/Monsters/hobgoblin_walk_0"),
                Resources.Load<Sprite>("Tower/Monsters/hobgoblin_walk_1"),
                Resources.Load<Sprite>("Tower/Monsters/hobgoblin_walk_2")
            };
            Sprite hobWind = Resources.Load<Sprite>("Tower/Monsters/hobgoblin_windup");
            Sprite hobAtk  = Resources.Load<Sprite>("Tower/Monsters/hobgoblin_cleave");
            Sprite hobHurt = Resources.Load<Sprite>("Tower/Monsters/hobgoblin_hurt");
            Sprite hobDie  = Resources.Load<Sprite>("Tower/Monsters/hobgoblin_die");

            Transform enemySpawnGroup = GameObject.Find("TowerDungeon_Map")?.transform.Find("Enemy_SpawnPoints");
            if (enemySpawnGroup != null) enemySpawnGroup.gameObject.SetActive(false);

            for (int i = 0; i < floor.goblinCount; i++)
            {
                Transform sp = enemySpawnGroup != null ? enemySpawnGroup.Find("Spawn_Goblin_" + i) : null;
                Vector2 p = sp != null ? (Vector2)sp.position : new Vector2(UnityEngine.Random.Range(1.0f, 6.8f), UnityEngine.Random.Range(-3.4f, 3.0f));
                var go = new GameObject("Goblin_" + i);
                go.transform.SetParent(root, false);
                go.transform.position = p;
                go.transform.localScale = new Vector3(0.48f, 0.48f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = gobIdle;

                monsters.Add(new MonsterActor
                {
                    kind = "goblin", go = go, sr = sr, scale = 0.48f,
                    maxHp = 68 + floor.floorNumber * 18, hp = 68 + floor.floorNumber * 18,
                    atk = 13 + floor.floorNumber * 3, speed = 2.45f, atkRange = 1.05f, atkInterval = 1.25f,
                    sprIdle = gobIdle, sprWalk = gobWalk, sprWindup = gobWind, sprAttack = gobAtk, sprHurt = gobHurt, sprDie = gobDie
                });
            }

            for (int i = 0; i < floor.hobgoblinCount; i++)
            {
                Transform sp = enemySpawnGroup != null ? enemySpawnGroup.Find("Spawn_Hobgoblin_" + i) : null;
                Vector2 p = sp != null ? (Vector2)sp.position : new Vector2(UnityEngine.Random.Range(2.4f, 6.8f), UnityEngine.Random.Range(-3.0f, 2.8f));
                var go = new GameObject("Hobgoblin_" + i);
                go.transform.SetParent(root, false);
                go.transform.position = p;
                go.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = hobIdle;

                monsters.Add(new MonsterActor
                {
                    kind = "hobgoblin", go = go, sr = sr, scale = 0.56f,
                    maxHp = 145 + floor.floorNumber * 32, hp = 145 + floor.floorNumber * 32,
                    atk = 22 + floor.floorNumber * 5, speed = 1.85f, atkRange = 1.35f, atkInterval = 1.65f,
                    sprIdle = hobIdle, sprWalk = hobWalk, sprWindup = hobWind, sprAttack = hobAtk, sprHurt = hobHurt, sprDie = hobDie
                });
            }

            if (floor.hasGolemBoss)
            {
                Sprite bmIdle = Resources.Load<Sprite>("Tower/Monsters/boss_golem_idle");
                Sprite bmWalk = Resources.Load<Sprite>("Tower/Monsters/boss_golem_walk");
                Sprite bmWind = Resources.Load<Sprite>("Tower/Monsters/boss_golem_windup");
                Sprite bmSlam = Resources.Load<Sprite>("Tower/Monsters/boss_golem_slam");

                Transform bsp = enemySpawnGroup != null ? enemySpawnGroup.Find("Spawn_Boss_Golem") : null;
                var bGo = new GameObject("BOSS_StoneGolem");
                bGo.transform.SetParent(root, false);
                bGo.transform.position = bsp != null ? (Vector2)bsp.position : new Vector2(5.4f, 0.2f);
                bGo.transform.localScale = new Vector3(0.66f, 0.66f, 1f);
                var bSr = bGo.AddComponent<SpriteRenderer>();
                bSr.sprite = bmIdle;

                int bossHp = floor.floorNumber >= 5 ? 920 : 620;
                bossActor = new MonsterActor
                {
                    kind = "golem", isBoss = true, go = bGo, sr = bSr, scale = 0.66f,
                    maxHp = bossHp, hp = bossHp,
                    atk = floor.floorNumber >= 5 ? 42 : 32, speed = 1.35f, atkRange = 1.85f, atkInterval = 2.0f,
                    sprIdle = bmIdle, sprWalk = new[] { bmIdle, bmWalk, bmIdle }, sprWindup = bmWind, sprAttack = bmSlam, sprHurt = bmIdle, sprDie = bmSlam
                };
                monsters.Add(bossActor);
            }

            totalEnemiesAtStart = monsters.Count;
        }

        private void BuildTowerHUD()
        {
            var cGo = new GameObject("TowerBattle_Canvas");
            uiCanvas = cGo.AddComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.sortingOrder = 100;
            var sc = cGo.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1280f, 720f);
            sc.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Left Party Cards
            for (int i = 0; i < allies.Count; i++)
            {
                var al = allies[i];
                var tpl = PickMeUpCatalog.Templates[al.data.templateId];
                var card = PickMeUpUIHelper.CreatePanel(cGo.transform, "PartyCard_" + i,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(138f, -45f - i * 62f), new Vector2(248f, 54f),
                    new Color(0.06f, 0.05f, 0.12f, 0.88f));
                PickMeUpUIHelper.CreateOutlineBorder(card, al.data.isAether ? new Color(0.95f, 0.80f, 0.35f, 0.9f) : new Color(0.45f, 0.38f, 0.62f, 0.8f), new Vector2(1.2f, 1.2f));

                var pImg = new GameObject("Port").AddComponent<Image>();
                pImg.transform.SetParent(card.transform, false);
                pImg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-94f, 0f);
                pImg.GetComponent<RectTransform>().sizeDelta = new Vector2(44f, 44f);
                pImg.preserveAspect = true;
                pImg.sprite = Resources.Load<Sprite>(tpl.portraitRes);

                var nm = PickMeUpUIHelper.CreateText(card.transform, "Name", $"{al.data.displayName} (Lv.{al.data.level})",
                    13.5f, tpl.nameColor, TextAlignmentOptions.Left, FontStyles.Bold);
                nm.GetComponent<RectTransform>().offsetMin = new Vector2(60f, 24f);
                nm.GetComponent<RectTransform>().offsetMax = new Vector2(-6f, -4f);

                var barBg = PickMeUpUIHelper.CreatePanel(card.transform, "HpBg",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(25f, -10f), new Vector2(174f, 14f),
                    new Color(0.18f, 0.08f, 0.10f, 1f));
                var fillGo = new GameObject("HpFill");
                fillGo.transform.SetParent(barBg.transform, false);
                var frt = fillGo.AddComponent<RectTransform>();
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
                frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                al.hpFill = fillGo.AddComponent<Image>();
                al.hpFill.sprite = PickMeUpUIHelper.SolidSprite;
                al.hpFill.type = Image.Type.Filled;
                al.hpFill.fillMethod = Image.FillMethod.Horizontal;
                al.hpFill.color = al.data.isAether ? new Color(0.32f, 0.78f, 0.96f, 1f) : new Color(0.34f, 0.86f, 0.44f, 1f);

                al.hpTxt = PickMeUpUIHelper.CreateText(barBg.transform, "HpTxt", $"{al.hp}/{al.maxHp}", 10.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);

                al.deadStamp = PickMeUpUIHelper.CreateText(card.transform, "Dead", "", 15f, new Color(1f, 0.25f, 0.30f, 1f), TextAlignmentOptions.Right, FontStyles.Bold);
                al.deadStamp.GetComponent<RectTransform>().offsetMax = new Vector2(-10f, 0f);
            }

            // Top Objective Banner + Tactical Mode Commands
            var topMid = PickMeUpUIHelper.CreatePanel(cGo.transform, "TopObj",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(470f, 46f),
                new Color(0.06f, 0.04f, 0.12f, 0.90f));
            PickMeUpUIHelper.CreateOutlineBorder(topMid, new Color(0.84f, 0.36f, 0.46f, 0.85f), new Vector2(1.2f, 1.2f));
            txtObjective = PickMeUpUIHelper.CreateText(topMid.transform, "Obj", $"{floor.title}", 15f, new Color(0.98f, 0.90f, 0.70f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);

            // Boss Bar if floor has Stone Golem
            if (bossActor != null)
            {
                bossBarRoot = PickMeUpUIHelper.CreatePanel(cGo.transform, "BossBar",
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(440f, 32f),
                    new Color(0.14f, 0.04f, 0.12f, 0.94f));
                PickMeUpUIHelper.CreateOutlineBorder(bossBarRoot, new Color(0.75f, 0.28f, 0.92f, 1f), new Vector2(1.5f, 1.5f));
                var bFillGo = new GameObject("BossFill");
                bFillGo.transform.SetParent(bossBarRoot.transform, false);
                var bfrt = bFillGo.AddComponent<RectTransform>();
                bfrt.anchorMin = Vector2.zero; bfrt.anchorMax = Vector2.one;
                bfrt.offsetMin = new Vector2(3f, 3f); bfrt.offsetMax = new Vector2(-3f, -3f);
                bossHpFill = bFillGo.AddComponent<Image>();
                bossHpFill.sprite = PickMeUpUIHelper.SolidSprite;
                bossHpFill.type = Image.Type.Filled;
                bossHpFill.fillMethod = Image.FillMethod.Horizontal;
                bossHpFill.color = new Color(0.74f, 0.22f, 0.88f, 1f);
                txtBossName = PickMeUpUIHelper.CreateText(bossBarRoot.transform, "BossTxt",
                    floor.floorNumber >= 5 ? "BOSS: Obsidian Golem Alpha" : "BOSS: Obsidian Stone Golem",
                    13.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            }

            // Bottom Control & Master Command Strip
            var bot = PickMeUpUIHelper.CreatePanel(cGo.transform, "BottomTacBar",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(820f, 52f),
                new Color(0.06f, 0.04f, 0.12f, 0.92f));
            PickMeUpUIHelper.CreateOutlineBorder(bot, new Color(0.76f, 0.60f, 0.28f, 0.85f), new Vector2(1.2f, 1.2f));

            txtSkillCd = PickMeUpUIHelper.CreateText(bot.transform, "ControlsHint",
                "Gerak: WASD  |  Serang: Spasi/Klik  |  Jurus [Q]: Siap",
                13.5f, new Color(0.84f, 0.92f, 1f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            txtSkillCd.GetComponent<RectTransform>().offsetMin = new Vector2(16f, 0f);

            string[] tLabels = { "[1] Serbu", "[2] Formasi", "[3] Bertahan" };
            for (int ti = 0; ti < 3; ti++)
            {
                TowerTacticMode m = (TowerTacticMode)ti;
                tacticButtons[ti] = PickMeUpUIHelper.CreateButton(bot.transform, "BtnTac_" + ti, tLabels[ti],
                    new Vector2(115f + ti * 112f, 0f), new Vector2(104f, 36f),
                    new Color(0.30f, 0.24f, 0.42f, 1f), () => SetTacticMode(m), 12.5f);
            }
            PickMeUpUIHelper.CreateButton(bot.transform, "BtnRetreat", "Mundur",
                new Vector2(368f, 0f), new Vector2(84f, 36f), new Color(0.58f, 0.20f, 0.24f, 1f),
                () => { if (!battleEnded) FinishBattle(false, true); }, 12.5f);

            txtTacticStatus = PickMeUpUIHelper.CreateText(cGo.transform, "TacNote", "", 13f, Color.clear);
            SetTacticMode(TowerTacticMode.Aggressive);
        }

        private void SetTacticMode(TowerTacticMode m)
        {
            tacticMode = m;
            for (int i = 0; i < 3; i++)
            {
                if (tacticButtons[i] != null)
                    tacticButtons[i].GetComponent<Image>().color = (i == (int)m) ? new Color(0.84f, 0.56f, 0.22f, 1f) : new Color(0.24f, 0.20f, 0.34f, 1f);
            }
        }

        private IEnumerator FloorIntroBannerRoutine()
        {
            var st = PickMeUpSaveManager.Current;
            if (!st.triggeredStoryIds.Contains(floor.introStoryId))
            {
                st.triggeredStoryIds.Add(floor.introStoryId);
                PickMeUpSaveManager.Save();
                var ui = StoryDialogueUI.EnsureInstance();
                yield return ui.PlayDialogueSequence(new[]
                {
                    new StoryDialogueUI.DialogueLine("Suara Sistem", $"[Memasuki {floor.title}. {floor.subtitle}]", null, "Menara Asteria", new Color(0.76f, 0.62f, 1f, 1f), voicePitch: 0.90f),
                    new StoryDialogueUI.DialogueLine("Aether", "Tetap rapat, jangan terpisah! Aku yang membuka jalan di depan!", "Stage1/aether_pixel_portrait", floor.title, new Color(0.84f, 0.88f, 0.98f, 1f), voicePitch: 0.95f)
                });
            }
        }

        private void Update()
        {
            if (battleEnded || (StoryDialogueUI.Instance != null && StoryDialogueUI.Instance.IsPlaying)) return;

            if (Input.GetKeyDown(KeyCode.Alpha1)) SetTacticMode(TowerTacticMode.Aggressive);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetTacticMode(TowerTacticMode.Formation);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetTacticMode(TowerTacticMode.Support);

            UpdateLeaderInput();
            UpdateAllyAI();
            UpdateMonstersAI();
            UpdateProjectiles();
            UpdateTraps();
            UpdateHUD();
            CheckBattleEnd();

            if (mainCam != null && leaderAether != null && leaderAether.go != null)
            {
                Vector3 shake = screenShake > 0f ? (Vector3)UnityEngine.Random.insideUnitCircle * screenShake : Vector3.zero;
                screenShake = Mathf.Max(0f, screenShake - Time.deltaTime * 1.8f);
                Vector3 camPos = new Vector3(Mathf.Clamp(leaderAether.go.transform.position.x * 0.35f, -2.5f, 2.5f),
                                             Mathf.Clamp(leaderAether.go.transform.position.y * 0.25f, -1.2f, 1.2f), -10f);
                mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, camPos, Time.deltaTime * 6f) + shake;
            }
        }

        private void UpdateLeaderInput()
        {
            if (leaderAether == null || !leaderAether.alive) return;
            float dt = Time.deltaTime;
            leaderAether.atkCd = Mathf.Max(0f, leaderAether.atkCd - dt);
            leaderAether.skillCd = Mathf.Max(0f, leaderAether.skillCd - dt);
            leaderAether.atkLock = Mathf.Max(0f, leaderAether.atkLock - dt);
            leaderAether.hurtFlash = Mathf.Max(0f, leaderAether.hurtFlash - dt);
            leaderAether.sr.color = leaderAether.hurtFlash > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;

            Vector2 move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (move.sqrMagnitude > 0.01f && leaderAether.atkLock <= 0f)
            {
                move.Normalize();
                leaderAether.facing = move;
                Vector3 p = leaderAether.go.transform.position + (Vector3)(move * 3.85f * dt);
                leaderAether.go.transform.position = ClampArena(p);
                leaderAether.animT += dt;
                int f = Mathf.FloorToInt(leaderAether.animT * 8f) % 4;
                if (Mathf.Abs(move.y) > Mathf.Abs(move.x) && move.y > 0f && leaderAether.anim.upWalk != null && leaderAether.anim.upWalk[f] != null)
                {
                    leaderAether.sr.sprite = leaderAether.anim.upWalk[f];
                    leaderAether.sr.flipX = false;
                }
                else
                {
                    leaderAether.sr.sprite = leaderAether.anim.rightWalk[f] ?? leaderAether.anim.downWalk[0];
                    if (Mathf.Abs(move.x) > 0.05f) leaderAether.sr.flipX = move.x < 0f;
                }
            }
            else if (leaderAether.atkLock <= 0f)
            {
                leaderAether.animT += dt;
                int f = Mathf.FloorToInt(leaderAether.animT * 4f) % 4;
                leaderAether.sr.sprite = leaderAether.anim.downWalk[f] ?? leaderAether.anim.downWalk[0];
            }
            leaderAether.sr.sortingOrder = Mathf.RoundToInt(-leaderAether.go.transform.position.y * 20f);

            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) && leaderAether.atkCd <= 0f)
            {
                PerformMeleeAttack(leaderAether, 1.95f, leaderAether.atk, 0.42f);
            }
            else if (Input.GetKeyDown(KeyCode.Q) && leaderAether.skillCd <= 0f)
            {
                leaderAether.skillCd = 4.0f;
                leaderAether.atkLock = 0.30f;
                leaderAether.sr.sprite = leaderAether.anim.skillFrame ?? leaderAether.anim.atkFrames[1] ?? leaderAether.anim.atkFrames[0];
                PlaySfx(sfxSwing, 0.85f, 1.25f);
                SpawnSlashEffect(leaderAether.go.transform.position, new Color(0.65f, 0.42f, 1f, 0.9f), 2.8f);
                foreach (var m in monsters)
                {
                    if (m.alive && Vector2.Distance(leaderAether.go.transform.position, m.go.transform.position) <= 2.95f)
                        DamageMonster(m, Mathf.RoundToInt(leaderAether.atk * 1.85f), leaderAether);
                }
                screenShake = 0.14f;
            }
        }

        private void UpdateAllyAI()
        {
            float dt = Time.deltaTime;
            foreach (var al in allies)
            {
                if (!al.alive || al == leaderAether) continue;
                al.atkCd = Mathf.Max(0f, al.atkCd - dt);
                al.skillCd = Mathf.Max(0f, al.skillCd - dt);
                al.atkLock = Mathf.Max(0f, al.atkLock - dt);
                al.hurtFlash = Mathf.Max(0f, al.hurtFlash - dt);
                al.sr.color = al.hurtFlash > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;

                MonsterActor target = FindNearestMonster(al.go.transform.position);
                Vector2 pos = al.go.transform.position;
                Vector2 leaderPos = (leaderAether != null && leaderAether.alive) ? (Vector2)leaderAether.go.transform.position : pos;

                // Role skill: Cleric heal pulse!
                if (al.data.templateId == "cleric_lyse" && al.skillCd <= 0f)
                {
                    AllyActor wounded = FindMostWoundedAlly();
                    if (wounded != null && (wounded.hp < wounded.maxHp * 0.85f || tacticMode == TowerTacticMode.Support))
                    {
                        al.skillCd = tacticMode == TowerTacticMode.Support ? 4.2f : 5.8f;
                        al.atkLock = 0.42f;
                        al.sr.sprite = al.anim.atkFrames[1] ?? al.anim.downWalk[0];
                        PlaySfx(sfxHeal, 0.65f, 1.2f);
                        int healAmt = Mathf.RoundToInt(al.atk * 1.75f);
                        foreach (var friend in allies)
                        {
                            if (!friend.alive) continue;
                            friend.hp = Mathf.Min(friend.maxHp, friend.hp + healAmt);
                            SpawnFloatingNumber(friend.go.transform.position, "+" + healAmt, new Color(0.45f, 1f, 0.58f, 1f));
                        }
                    }
                }

                Vector2 desiredPos = pos;
                bool wantMove = false;

                if (tacticMode == TowerTacticMode.Formation && Vector2.Distance(pos, leaderPos) > 2.6f)
                {
                    desiredPos = leaderPos;
                    wantMove = true;
                }
                else if (target != null)
                {
                    float prefRange = (al.data.templateId == "scout_jenna" || al.data.templateId == "cleric_lyse" || al.data.templateId == "town_scholar") ? 3.4f
                                    : (al.data.templateId == "spear_velkist" ? 1.85f : 1.35f);
                    if (tacticMode == TowerTacticMode.Support && al.data.templateId == "cleric_lyse") prefRange = 4.1f;

                    float dist = Vector2.Distance(pos, target.go.transform.position);
                    if (dist > prefRange)
                    {
                        desiredPos = target.go.transform.position;
                        wantMove = true;
                    }
                    else if (al.atkCd <= 0f)
                    {
                        Vector2 aim = ((Vector2)target.go.transform.position - pos).normalized;
                        al.facing = aim;
                        al.sr.flipX = aim.x < 0f;
                        if (prefRange > 2.5f)
                        {
                            al.atkCd = 1.05f;
                            al.atkLock = 0.28f;
                            al.sr.sprite = al.anim.atkFrames[3] ?? al.anim.atkFrames[0];
                            SpawnProjectile(al, pos + aim * 0.35f, aim, al.atk);
                        }
                        else
                        {
                            PerformMeleeAttack(al, prefRange + 0.35f, al.atk, 0.78f);
                        }
                    }
                }

                if (wantMove && al.atkLock <= 0f)
                {
                    Vector2 dir = (desiredPos - pos).normalized;
                    al.facing = dir;
                    pos += dir * (2.9f * dt);
                    al.go.transform.position = ClampArena(pos);
                    al.animT += dt;
                    int wf = Mathf.FloorToInt(al.animT * 7f) % 4;
                    al.sr.sprite = al.anim.rightWalk[wf] ?? al.anim.downWalk[0];
                    if (Mathf.Abs(dir.x) > 0.05f) al.sr.flipX = dir.x < 0f;
                }
                else if (al.atkLock <= 0f)
                {
                    al.animT += dt;
                    int wf = Mathf.FloorToInt(al.animT * 3f) % 4;
                    al.sr.sprite = al.anim.downWalk[wf] ?? al.anim.downWalk[0];
                }
                al.sr.sortingOrder = Mathf.RoundToInt(-al.go.transform.position.y * 20f);
            }
        }

        private void PerformMeleeAttack(AllyActor al, float range, int dmg, float cooldown)
        {
            al.atkCd = cooldown;
            al.atkLock = 0.26f;
            al.sr.sprite = al.anim.atkFrames[1] ?? al.anim.atkFrames[0];
            al.sr.flipX = al.facing.x < 0f;
            PlaySfx(sfxSwing, 0.55f, UnityEngine.Random.Range(0.95f, 1.15f));
            SpawnSlashEffect((Vector2)al.go.transform.position + al.facing * 0.7f, Color.white, 1.1f);

            foreach (var m in monsters)
            {
                if (!m.alive) continue;
                float d = Vector2.Distance(al.go.transform.position, m.go.transform.position);
                if (d <= range)
                {
                    DamageMonster(m, dmg, al);
                    if (al.data.templateId != "spear_velkist" && al != leaderAether) break;
                }
            }
        }

        private void UpdateMonstersAI()
        {
            float dt = Time.deltaTime;
            foreach (var m in monsters)
            {
                if (!m.alive) continue;
                m.atkCd = Mathf.Max(0f, m.atkCd - dt);
                m.hurtTimer = Mathf.Max(0f, m.hurtTimer - dt);
                m.sr.color = m.hurtTimer > 0f ? new Color(1f, 0.50f, 0.50f, 1f) : Color.white;

                if (m.isBoss)
                {
                    m.slamCycle += dt;
                    if (m.isSlamming)
                    {
                        m.windupTimer -= dt;
                        m.sr.sprite = m.sprWindup;
                        if (m.windupTimer <= 0f)
                        {
                            m.isSlamming = false;
                            m.sr.sprite = m.sprAttack;
                            if (m.warnRingGo != null) Destroy(m.warnRingGo);
                            PlaySfx(sfxSlam, 0.9f, 0.7f);
                            screenShake = 0.28f;
                            SpawnSlashEffect(m.slamTarget, new Color(0.76f, 0.28f, 1f, 0.95f), 2.5f);
                            foreach (var al in allies)
                            {
                                if (al.alive && Vector2.Distance(al.go.transform.position, m.slamTarget) <= 2.35f)
                                    DamageAlly(al, Mathf.RoundToInt(m.atk * 1.45f));
                            }
                            m.atkCd = 1.4f;
                        }
                        continue;
                    }
                    else if (m.slamCycle >= 6.5f)
                    {
                        AllyActor any = FindNearestAlly(m.go.transform.position);
                        if (any != null)
                        {
                            m.slamCycle = 0f;
                            m.isSlamming = true;
                            m.windupTimer = 1.05f;
                            m.slamTarget = any.go.transform.position;
                            m.warnRingGo = new GameObject("GolemSlamTelegraph");
                            m.warnRingGo.transform.position = m.slamTarget;
                            m.warnRingGo.transform.localScale = new Vector3(4.5f, 2.8f, 1f);
                            var wr = m.warnRingGo.AddComponent<SpriteRenderer>();
                            wr.sprite = Resources.Load<Sprite>("Story/Childhood/Env/rift_ground_glow") ?? PickMeUpUIHelper.SolidSprite;
                            wr.color = new Color(0.95f, 0.22f, 0.55f, 0.65f);
                            wr.sortingOrder = -360;
                            continue;
                        }
                    }
                }

                AllyActor target = FindNearestAlly(m.go.transform.position);
                if (target == null) continue;

                Vector2 pos = m.go.transform.position;
                Vector2 tPos = target.go.transform.position;
                float dist = Vector2.Distance(pos, tPos);

                if (m.isWindingUp)
                {
                    m.windupTimer -= dt;
                    m.sr.sprite = m.sprWindup;
                    if (m.windupTimer <= 0f)
                    {
                        m.isWindingUp = false;
                        m.atkCd = m.atkInterval;
                        m.sr.sprite = m.sprAttack;
                        if (dist <= m.atkRange + 0.45f)
                            DamageAlly(target, m.atk);
                    }
                }
                else if (dist <= m.atkRange && m.atkCd <= 0f)
                {
                    m.isWindingUp = true;
                    m.windupTimer = 0.34f;
                    m.sr.flipX = tPos.x < pos.x;
                }
                else if (dist > m.atkRange * 0.85f && m.hurtTimer <= 0f)
                {
                    Vector2 dir = (tPos - pos).normalized;
                    pos += dir * (m.speed * dt);
                    m.go.transform.position = ClampArena(pos);
                    m.animT += dt;
                    m.sr.sprite = m.sprWalk[Mathf.FloorToInt(m.animT * 6f) % m.sprWalk.Length] ?? m.sprIdle;
                    m.sr.flipX = dir.x < 0f;
                }
                m.sr.sortingOrder = Mathf.RoundToInt(-m.go.transform.position.y * 20f);
            }
        }

        private void UpdateProjectiles()
        {
            float dt = Time.deltaTime;
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                if (p.go == null) { projectiles.RemoveAt(i); continue; }
                p.life -= dt;
                p.go.transform.position += (Vector3)(p.dir * p.speed * dt);
                bool hit = false;
                foreach (var m in monsters)
                {
                    if (m.alive && Vector2.Distance(p.go.transform.position, m.go.transform.position) <= (m.isBoss ? 1.15f : 0.72f))
                    {
                        DamageMonster(m, p.dmg, p.owner);
                        hit = true;
                        break;
                    }
                }
                if (hit || p.life <= 0f)
                {
                    Destroy(p.go);
                    projectiles.RemoveAt(i);
                }
            }
        }

        private void UpdateTraps()
        {
            float dt = Time.deltaTime;
            foreach (var t in traps)
            {
                t.hitCooldown = Mathf.Max(0f, t.hitCooldown - dt);
                float cycle = (Time.time + t.phaseOffset) % 3.6f;
                t.active = cycle >= 2.0f;
                t.sr.sprite = t.active ? t.openSpr : t.grateSpr;
                t.sr.color = (cycle >= 1.4f && !t.active) ? new Color(1f, 0.6f, 0.6f, 1f) : Color.white;

                if (t.active && t.hitCooldown <= 0f)
                {
                    foreach (var al in allies)
                    {
                        if (al.alive && Vector2.Distance(al.go.transform.position, t.pos) <= 0.48f)
                        {
                            t.hitCooldown = 0.85f;
                            DamageAlly(al, 12 + floor.floorNumber * 3);
                        }
                    }
                }
            }
        }

        private void DamageMonster(MonsterActor m, int dmg, AllyActor attacker)
        {
            if (!m.alive) return;
            m.hp -= dmg;
            m.hurtTimer = 0.16f;
            if (!m.isBoss && m.sprHurt != null) m.sr.sprite = m.sprHurt;
            PlaySfx(sfxHit, 0.50f, UnityEngine.Random.Range(0.9f, 1.15f));
            SpawnFloatingNumber(m.go.transform.position, dmg.ToString(), new Color(1f, 0.88f, 0.35f, 1f));

            if (m.hp <= 0)
            {
                m.alive = false;
                if (m.warnRingGo != null) Destroy(m.warnRingGo);
                m.sr.sprite = m.sprDie;
                if (attacker != null) attacker.killsGained++;
                StartCoroutine(FadeAndDestroyRoutine(m.go, 0.55f));
            }
        }

        private void DamageAlly(AllyActor al, int rawDmg)
        {
            if (!al.alive) return;
            int dmg = Mathf.Max(2, rawDmg - Mathf.RoundToInt(al.def * 0.65f));
            al.hp -= dmg;
            al.hurtFlash = 0.22f;
            PlaySfx(sfxHit, 0.45f, 0.78f);
            SpawnFloatingNumber(al.go.transform.position, "-" + dmg, new Color(1f, 0.32f, 0.36f, 1f));

            if (al.hp <= 0)
            {
                al.hp = 0;
                al.alive = false;
                PlaySfx(sfxDeath, 0.78f, 0.65f);
                if (al.deadStamp != null) al.deadStamp.text = "[GUGUR]";
                al.sr.color = new Color(0.4f, 0.2f, 0.25f, 0.55f);
                al.go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                if (al == leaderAether)
                    FinishBattle(false, false);
            }
        }

        private void CheckBattleEnd()
        {
            if (battleEnded) return;
            int aliveEnemies = 0;
            foreach (var m in monsters) if (m.alive) aliveEnemies++;
            if (aliveEnemies == 0) FinishBattle(true, false);
        }

        private void FinishBattle(bool victory, bool manualRetreat)
        {
            if (battleEnded) return;
            battleEnded = true;

            var st = PickMeUpSaveManager.Current;
            st.expeditionCount++;
            st.lastRunFloor = floor.floorNumber;
            st.lastRunVictory = victory;
            st.pendingDeadHeroNames.Clear();

            // Terapkan PERMADEATH permanen untuk rekan AI yang gugur!
            foreach (var al in allies)
            {
                al.data.kills += al.killsGained;
                if (!al.alive && !al.data.isAether)
                {
                    al.data.isAlive = false;
                    al.data.inParty = false;
                    al.data.diedOnFloor = floor.floorNumber;
                    st.pendingDeadHeroNames.Add(al.data.displayName);
                    st.fallenMemorial.Add(new FallenMemorialEntry
                    {
                        heroName = al.data.displayName,
                        templateId = al.data.templateId,
                        rarity = al.data.rarity,
                        floorNumber = floor.floorNumber,
                        farewellNote = "Gugur bertarung mendampingi Aether di Menara."
                    });
                }
                else if (al.alive)
                {
                    int expGain = victory ? (65 + floor.floorNumber * 28) : 20;
                    al.data.exp += expGain;
                    while (al.data.exp >= al.data.level * 100)
                    {
                        al.data.exp -= al.data.level * 100;
                        al.data.level++;
                    }
                    al.data.hunger = Mathf.Clamp(al.data.hunger + (victory ? 20f : 26f), 0f, 100f);
                    al.data.energy = Mathf.Clamp(al.data.energy - (victory ? 24f : 34f), 0f, 100f);
                    al.data.fatigue = Mathf.Clamp(al.data.fatigue + (victory ? 16 : 26), 0, 100);
                    al.data.mood = Mathf.Clamp(al.data.mood + (victory ? 10f : -16f), 0f, 100f);
                    al.data.currentThought = victory
                        ? $"Berhasil selamat dari Lantai {floor.floorNumber}! Waktunya makan & istirahat."
                        : $"Lantai {floor.floorNumber} berat sekali... perlu latihan & istirahat.";
                }
            }

            // Kehilangan rekan mengguncang moral semua anggota party & perkuat ikatan penyintas
            var survivors = new List<AllyActor>();
            foreach (var al in allies) if (al.alive) survivors.Add(al);
            for (int i = 0; i < survivors.Count; i++)
            {
                for (int j = i + 1; j < survivors.Count; j++)
                {
                    int dAff = victory ? 5 : 2;
                    survivors[i].data.AdjustRelation(survivors[j].data, dAff);
                    survivors[j].data.AdjustRelation(survivors[i].data, dAff);
                }
                if (st.pendingDeadHeroNames.Count > 0)
                {
                    survivors[i].data.mood = Mathf.Clamp(survivors[i].data.mood - 22f, 0f, 100f);
                    survivors[i].data.currentThought = "Masih terpukul kehilangan rekan di Menara...";
                }
            }
            PickMeUpSaveManager.LogTownEvent(victory
                ? $"Ekspedisi Lantai {floor.floorNumber} menang! Tim pulang ke Townia."
                : $"Ekspedisi Lantai {floor.floorNumber} mundur ke Townia.");

            int gateLvl = Mathf.Max(1, PickMeUpSaveManager.GetBuildingLevel(BuildingType.TowerGate));
            float bonusMult = 1f + (gateLvl - 1) * 0.15f;
            int goldEarned = victory ? Mathf.RoundToInt(floor.rewardGold * bonusMult) : (manualRetreat ? 40 : 60);
            int soulEarned = victory ? floor.rewardSoulStones : 25;
            int oreEarned  = victory ? floor.rewardIronOre : 4;

            st.gold += goldEarned;
            st.soulStones += soulEarned;
            st.ironOre += oreEarned;
            if (victory && floor.floorNumber > st.highestFloorCleared)
                st.highestFloorCleared = floor.floorNumber;

            PickMeUpSaveManager.Save();

            if (victory) PlaySfx(sfxVictory, 0.85f, 1.05f);
            ShowResultModal(victory, manualRetreat, goldEarned, soulEarned, oreEarned);
        }

        private void ShowResultModal(bool victory, bool retreated, int g, int s, int o)
        {
            if (resultModalRoot != null) Destroy(resultModalRoot);
            resultModalRoot = PickMeUpUIHelper.CreatePanel(uiCanvas.transform, "ResultModal",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.01f, 0.05f, 0.80f));
            var win = PickMeUpUIHelper.CreatePanel(resultModalRoot.transform, "Window",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 360f),
                new Color(0.09f, 0.06f, 0.15f, 0.98f), true);

            string title = victory ? $"LANTAI {floor.floorNumber} DITAKLUKKAN!" : (retreated ? "TIM DITARIK MUNDUR" : "EKSTRAKSI DARURAT (KALAH)");
            Color tCol = victory ? new Color(1f, 0.86f, 0.36f, 1f) : new Color(0.98f, 0.42f, 0.48f, 1f);
            PickMeUpUIHelper.CreateText(win.transform, "Title", title, 23f, tCol, TextAlignmentOptions.Top, FontStyles.Bold).GetComponent<RectTransform>().offsetMax = new Vector2(0f, -22f);

            string lostStr = PickMeUpSaveManager.Current.pendingDeadHeroNames.Count > 0
                ? $"\n\n[KEHILANGAN PERMANEN]: {string.Join(", ", PickMeUpSaveManager.Current.pendingDeadHeroNames)} gugur di lantai ini!"
                : "\n\nSeluruh anggota party berhasil selamat pulang.";

            string body = $"Rampasan Ekspedisi:\n+ {g} Gold   |   + {s} Soul Stone   |   + {o} Iron Ore" + lostStr;
            var bTxt = PickMeUpUIHelper.CreateText(win.transform, "Body", body, 16f, Color.white, TextAlignmentOptions.Center);
            bTxt.GetComponent<RectTransform>().offsetMin = new Vector2(30f, 95f);
            bTxt.GetComponent<RectTransform>().offsetMax = new Vector2(-30f, -80f);

            PickMeUpUIHelper.CreateButton(win.transform, "BtnReturnHub", "Kembali ke Townia",
                new Vector2(0f, -120f), new Vector2(280f, 44f), new Color(0.32f, 0.56f, 0.84f, 1f),
                () => SceneManager.LoadScene("Hub_Island"), 16f);
        }

        private void UpdateHUD()
        {
            int aliveEnemies = 0;
            foreach (var m in monsters) if (m.alive) aliveEnemies++;
            if (txtObjective != null)
                txtObjective.text = $"{floor.title}  |  Musuh: {aliveEnemies}/{totalEnemiesAtStart}";

            if (txtSkillCd != null && leaderAether != null)
                txtSkillCd.text = leaderAether.skillCd <= 0.05f
                    ? "Gerak: WASD  |  Serang: Spasi/Klik  |  Jurus [Q]: SIAP!"
                    : $"Gerak: WASD  |  Serang: Spasi/Klik  |  Jurus [Q]: {leaderAether.skillCd:F1}s";

            foreach (var al in allies)
            {
                if (al.hpFill != null) al.hpFill.fillAmount = Mathf.Clamp01((float)al.hp / Mathf.Max(1, al.maxHp));
                if (al.hpTxt != null)  al.hpTxt.text = al.alive ? $"{al.hp}/{al.maxHp}" : "GUGUR";
            }
            if (bossActor != null && bossHpFill != null)
            {
                bossHpFill.fillAmount = Mathf.Clamp01((float)bossActor.hp / Mathf.Max(1, bossActor.maxHp));
                if (!bossActor.alive && bossBarRoot != null) bossBarRoot.SetActive(false);
            }
        }

        private MonsterActor FindNearestMonster(Vector2 p)
        {
            MonsterActor best = null; float bd = 999f;
            foreach (var m in monsters)
            {
                if (!m.alive) continue;
                float d = Vector2.Distance(p, m.go.transform.position);
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        private AllyActor FindNearestAlly(Vector2 p)
        {
            AllyActor best = null; float bd = 999f;
            foreach (var al in allies)
            {
                if (!al.alive) continue;
                float d = Vector2.Distance(p, al.go.transform.position);
                if (d < bd) { bd = d; best = al; }
            }
            return best;
        }

        private AllyActor FindMostWoundedAlly()
        {
            AllyActor best = null; float bestPct = 2f;
            foreach (var al in allies)
            {
                if (!al.alive) continue;
                float pct = (float)al.hp / Mathf.Max(1, al.maxHp);
                if (pct < bestPct) { bestPct = pct; best = al; }
            }
            return best;
        }

        private Vector3 ClampArena(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, arenaMinX, arenaMaxX);
            p.y = Mathf.Clamp(p.y, arenaMinY, arenaMaxY);
            p.z = 0f;
            return p;
        }

        private void SpawnProjectile(AllyActor owner, Vector2 start, Vector2 dir, int dmg)
        {
            var go = new GameObject("HeroBolt");
            go.transform.position = start;
            go.transform.localScale = new Vector3(0.28f, 0.12f, 1f);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PickMeUpUIHelper.SolidSprite;
            sr.color = owner.data.templateId == "cleric_lyse" ? new Color(0.75f, 0.55f, 1f, 1f) : new Color(0.95f, 0.88f, 0.52f, 1f);
            sr.sortingOrder = 55;
            projectiles.Add(new Projectile { go = go, dir = dir, speed = 8.5f, dmg = dmg, life = 1.2f, owner = owner });
        }

        private void SpawnSlashEffect(Vector2 pos, Color col, float scale)
        {
            var go = new GameObject("SlashFx");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("FX/fx_slash_cross") ?? PickMeUpUIHelper.SolidSprite;
            sr.color = col;
            sr.sortingOrder = 95;
            StartCoroutine(FadeAndDestroyRoutine(go, 0.22f));
        }

        private void SpawnFloatingNumber(Vector2 pos, string text, Color col)
        {
            var go = new GameObject("DmgNum");
            go.transform.position = new Vector3(pos.x, pos.y + 0.55f, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            if (PickMeUpUIHelper.Font != null) tmp.font = PickMeUpUIHelper.Font;
            tmp.text = text;
            tmp.fontSize = 3.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = col;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = Color.black;
            var mr = tmp.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 160;
            StartCoroutine(FloatTextUpRoutine(go, tmp));
        }

        private IEnumerator FloatTextUpRoutine(GameObject go, TMP_Text tmp)
        {
            Vector3 s = go.transform.position;
            float t = 0f;
            while (t < 0.55f && go != null)
            {
                t += Time.deltaTime;
                float u = t / 0.55f;
                go.transform.position = s + new Vector3(0f, u * 0.65f, 0f);
                if (tmp != null) { var c = tmp.color; c.a = 1f - u; tmp.color = c; }
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private IEnumerator FadeAndDestroyRoutine(GameObject go, float dur)
        {
            if (go == null) yield break;
            var sr = go.GetComponent<SpriteRenderer>();
            float t = 0f;
            while (t < dur && go != null)
            {
                t += Time.deltaTime;
                if (sr != null) { var c = sr.color; c.a = 1f - Mathf.Clamp01(t / dur); sr.color = c; }
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
