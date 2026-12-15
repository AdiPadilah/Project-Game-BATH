using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PickMeUp
{
    public enum BuildingType
    {
        None = 0,
        TowerGate = 1,
        SummonShrine = 2,
        Barracks = 3,
        Forge = 4,
        TrainingGround = 5,
        Tavern = 6
    }

    public enum TowerTacticMode
    {
        Aggressive = 0, // [1] Fokus serang bebas
        Formation = 1,  // [2] Rapat lindungi Aether
        Support = 2     // [3] Prioritaskan heal & bertahan
    }

    [Serializable]
    public class IslandSlotData
    {
        public int slotId;
        public string label;
        public float posX;
        public float posY;
        public BuildingType building;
        public int level;
        public int plotLevel;
        public bool isCoreLocked; // TowerGate / SummonShrine tetap boleh dipindah jika diinginkan atau ditukar, tapi ditandai core
    }

    [Serializable]
    public class HeroInstanceData
    {
        public string uid;
        public string templateId;
        public string displayName;
        public string role;
        public int rarity;      // 1..4 bintang
        public int level;
        public int exp;
        public int weaponTier;  // 0..5 (dari Forge)
        public int armorTier;   // 0..5 (dari Forge)
        public int baseMaxHp;
        public int baseAtk;
        public int baseDef;
        public bool isAlive = true;
        public bool isAether = false;
        public bool inParty = false;
        public int diedOnFloor = 0;
        public int kills = 0;
        public int fatigue = 0; // 0..100

        public int EffectiveMaxHp => baseMaxHp + (level - 1) * 18 + armorTier * 22 + rarity * 12;
        public int EffectiveAtk   => baseAtk   + (level - 1) * 4  + weaponTier * 6 + rarity * 3;
        public int EffectiveDef   => baseDef   + (level - 1) * 2  + armorTier * 4;
    }

    [Serializable]
    public class FallenMemorialEntry
    {
        public string heroName;
        public string templateId;
        public int rarity;
        public int floorNumber;
        public string farewellNote;
    }

    [Serializable]
    public class PickMeUpSaveState
    {
        public int masterLevel = 1;
        public int gold = 420;
        public int soulStones = 240;
        public int ironOre = 25;
        public int highestFloorCleared = 0;
        public int selectedFloor = 1;
        public int eloraClues = 0;
        public int expeditionCount = 0;

        public List<IslandSlotData> slots = new List<IslandSlotData>();
        public List<HeroInstanceData> heroes = new List<HeroInstanceData>();
        public List<FallenMemorialEntry> fallenMemorial = new List<FallenMemorialEntry>();
        public List<string> triggeredStoryIds = new List<string>();

        // Pending aftermath notification ketika pulang dari Menara
        public int lastRunFloor = 0;
        public bool lastRunVictory = false;
        public List<string> pendingDeadHeroNames = new List<string>();
    }

    public class HeroTemplateInfo
    {
        public string id;
        public string defaultName;
        public string role;
        public int rarity;
        public int baseHp;
        public int baseAtk;
        public int baseDef;
        public string portraitRes;
        public string spritePrefix;
        public bool usesHubSheet; // true: Hub/Heroes/<prefix>_{down,right,atk}_{0..3}, false: Story/Town or Stage1 Aether
        public string townPrefix;   // fallback for 1-2 star town recruits
        public string introQuote;
        public Color nameColor;
    }

    public class FloorConfig
    {
        public int floorNumber;
        public string title;
        public string subtitle;
        public string tileTheme; // "slate", "ruin", "rune"
        public int goblinCount;
        public int hobgoblinCount;
        public bool hasGolemBoss;
        public int spikeTrapCount;
        public int rewardGold;
        public int rewardSoulStones;
        public int rewardIronOre;
        public string introStoryId;
    }

    public static class PickMeUpCatalog
    {
        public static readonly Dictionary<string, HeroTemplateInfo> Templates = new Dictionary<string, HeroTemplateInfo>
        {
            ["aether"] = new HeroTemplateInfo
            {
                id = "aether", defaultName = "Aether", role = "Komandan / Pedang", rarity = 3,
                baseHp = 185, baseAtk = 26, baseDef = 9,
                portraitRes = "Stage1/aether_pixel_portrait", spritePrefix = "Stage1/aether", usesHubSheet = false,
                introQuote = "Sampai Elora kembali ke sisiku, menara ini bukan apa-apa bagiku.",
                nameColor = new Color(0.78f, 0.85f, 1.0f, 1f)
            },
            ["scout_jenna"] = new HeroTemplateInfo
            {
                id = "scout_jenna", defaultName = "Sera", role = "Pengintai / Busur & Belati", rarity = 4,
                baseHp = 135, baseAtk = 32, baseDef = 6,
                portraitRes = "Hub/Heroes/hero_scout_portrait", spritePrefix = "Hub/Heroes/hero_scout", usesHubSheet = true,
                introQuote = "Jadi kau Master barunya? Selama bayarannya sepadan dan tidak membuang nyawaku sia-sia, aku ikut.",
                nameColor = new Color(0.68f, 0.96f, 0.82f, 1f)
            },
            ["spear_velkist"] = new HeroTemplateInfo
            {
                id = "spear_velkist", defaultName = "Kael", role = "Vanguard / Tombak", rarity = 4,
                baseHp = 165, baseAtk = 30, baseDef = 8,
                portraitRes = "Hub/Heroes/hero_spear_portrait", spritePrefix = "Hub/Heroes/hero_spear", usesHubSheet = true,
                introQuote = "Jangan menghalangi ujung tombakku. Aku hanya peduli cara menembus lantai berikutnya.",
                nameColor = new Color(1.0f, 0.65f, 0.62f, 1f)
            },
            ["shield_bram"] = new HeroTemplateInfo
            {
                id = "shield_bram", defaultName = "Bram", role = "Benteng / Perisai Berat", rarity = 3,
                baseHp = 245, baseAtk = 20, baseDef = 15,
                portraitRes = "Hub/Heroes/hero_shield_portrait", spritePrefix = "Hub/Heroes/hero_shield", usesHubSheet = true,
                introQuote = "Berdirilah di belakang perisaiku, Nak. Selama aku masih berdiri, tak ada Goblin yang lewat.",
                nameColor = new Color(0.98f, 0.84f, 0.54f, 1f)
            },
            ["cleric_lyse"] = new HeroTemplateInfo
            {
                id = "cleric_lyse", defaultName = "Elowen", role = "Pendeta / Pemulih & Barrier", rarity = 4,
                baseHp = 145, baseAtk = 21, baseDef = 7,
                portraitRes = "Hub/Heroes/hero_cleric_portrait", spritePrefix = "Hub/Heroes/hero_cleric", usesHubSheet = true,
                introQuote = "Cahaya di menara ini terasa dingin... namun doaku masih sanggup menutup luka kalian.",
                nameColor = new Color(0.86f, 0.74f, 1.0f, 1f)
            },
            ["town_spear"] = new HeroTemplateInfo
            {
                id = "town_spear", defaultName = "Garin", role = "Prajurit Tombak (1*)", rarity = 1,
                baseHp = 115, baseAtk = 16, baseDef = 5,
                portraitRes = "Story/Childhood/Town/npc_guard_spear_down_0", townPrefix = "Story/Childhood/Town/npc_guard_spear", usesHubSheet = false,
                introQuote = "Aku cuma penjaga gerbang... tolong jangan lempar aku ke barisan paling depan!",
                nameColor = new Color(0.82f, 0.84f, 0.88f, 1f)
            },
            ["town_shield"] = new HeroTemplateInfo
            {
                id = "town_shield", defaultName = "Doran", role = "Pengawal Perisai (1*)", rarity = 1,
                baseHp = 135, baseAtk = 14, baseDef = 8,
                portraitRes = "Story/Childhood/Town/npc_guard_shield_down_0", townPrefix = "Story/Childhood/Town/npc_guard_shield", usesHubSheet = false,
                introQuote = "Tangan gemetar, tapi perisai kayu ini masih kuat menahan satu-dua pukulan.",
                nameColor = new Color(0.82f, 0.84f, 0.88f, 1f)
            },
            ["town_scholar"] = new HeroTemplateInfo
            {
                id = "town_scholar", defaultName = "Mirel", role = "Pelajar Sihir (2*)", rarity = 2,
                baseHp = 120, baseAtk = 22, baseDef = 5,
                portraitRes = "Story/Childhood/Town/npc_scholar_down_0", townPrefix = "Story/Childhood/Town/npc_scholar", usesHubSheet = false,
                introQuote = "Catatan akademiku bilang menara ini menyerap jiwa... aku harus mencatat semuanya!",
                nameColor = new Color(0.72f, 0.90f, 1.0f, 1f)
            }
        };

        public static readonly FloorConfig[] Floors = new FloorConfig[]
        {
            new FloorConfig
            {
                floorNumber = 1, title = "Lantai 1 - Gerbang Kabut Goblin",
                subtitle = "Ujian Pertama: Tunjukkan pada Master apakah tim ini layak hidup.",
                tileTheme = "slate", goblinCount = 6, hobgoblinCount = 0, hasGolemBoss = false, spikeTrapCount = 2,
                rewardGold = 240, rewardSoulStones = 130, rewardIronOre = 14, introStoryId = "floor1_intro"
            },
            new FloorConfig
            {
                floorNumber = 2, title = "Lantai 2 - Sarang Perampok Batu",
                subtitle = "Kapten Hobgoblin memimpin serangan di lorong lumut.",
                tileTheme = "ruin", goblinCount = 6, hobgoblinCount = 2, hasGolemBoss = false, spikeTrapCount = 3,
                rewardGold = 380, rewardSoulStones = 175, rewardIronOre = 22, introStoryId = "floor2_intro"
            },
            new FloorConfig
            {
                floorNumber = 3, title = "Lantai 3 - Lembah Jerat Besi",
                subtitle = "Duri jebakan dan barisan Hobgoblin menguji formasi Master.",
                tileTheme = "ruin", goblinCount = 5, hobgoblinCount = 4, hasGolemBoss = false, spikeTrapCount = 5,
                rewardGold = 540, rewardSoulStones = 230, rewardIronOre = 32, introStoryId = "floor3_intro"
            },
            new FloorConfig
            {
                floorNumber = 4, title = "Lantai 4 - Altar Penjaga Obsidian",
                subtitle = "BOSS: Stone Golem bangkit menjaga fragmen ingatan Asteria!",
                tileTheme = "rune", goblinCount = 4, hobgoblinCount = 2, hasGolemBoss = true, spikeTrapCount = 4,
                rewardGold = 820, rewardSoulStones = 320, rewardIronOre = 48, introStoryId = "floor4_intro"
            },
            new FloorConfig
            {
                floorNumber = 5, title = "Lantai 5 - Puncak Retakan Pertama",
                subtitle = "BOSS ALPHA: Hancurkan inti menara untuk membuka jejak Putri Elora.",
                tileTheme = "rune", goblinCount = 5, hobgoblinCount = 4, hasGolemBoss = true, spikeTrapCount = 5,
                rewardGold = 1300, rewardSoulStones = 500, rewardIronOre = 75, introStoryId = "floor5_intro"
            }
        };

        public static string GetBuildingTitle(BuildingType t)
        {
            switch (t)
            {
                case BuildingType.TowerGate:      return "Gerbang Menara (Rift)";
                case BuildingType.SummonShrine:   return "Altar Summon Hero";
                case BuildingType.Barracks:       return "Barak & Formasi Party";
                case BuildingType.Forge:          return "Pandai Besi (Forge)";
                case BuildingType.TrainingGround: return "Arena Latihan";
                case BuildingType.Tavern:         return "Tavern & Kisah Pulau";
                default:                          return "Petak Tanah Kosong";
            }
        }

        public static string GetBuildingDesc(BuildingType t, int lvl)
        {
            switch (t)
            {
                case BuildingType.TowerGate:
                    return "Pintu masuk Lantai Menara. Upgrade memperkaya rampasan Gold (+15%/Lv) & membuka bonus taktik.";
                case BuildingType.SummonShrine:
                    return $"Panggil hero baru dari celah dimensi (100 Soul Stone). Peluang 3*-4* meningkat (+8%/Lv). [Lv.{lvl}]";
                case BuildingType.Barracks:
                    return $"Kapasitas hero maksimal: {3 + lvl * 2} hero, regen pemulihan antar lantai meningkat. [Lv.{lvl}]";
                case BuildingType.Forge:
                    return $"Tempa senjata & armor party memakai Iron Ore + Gold (Batas Tier: Lv.{lvl}).";
                case BuildingType.TrainingGround:
                    return $"Latih EXP & stat hero secara aman di pulau tanpa risiko mati di menara. Diskon biaya & bonus EXP +{lvl * 15}%.";
                case BuildingType.Tavern:
                    return $"Buka obrolan & ikatan cerita hero di pulau, plus pulihkan kelelahan tim. [Lv.{lvl}]";
                default:
                    return "Master bisa membangun fasilitas baru di sini atau memindahkan bangunan lain ke slot ini.";
            }
        }

        public static string GetBuildingSpritePath(BuildingType t, int lvl, int plotLvl)
        {
            switch (t)
            {
                case BuildingType.TowerGate:      return "Hub/Env/hub_tower_gate";
                case BuildingType.SummonShrine:   return "Hub/Env/hub_summon_shrine";
                case BuildingType.Barracks:       return lvl >= 2 ? "Hub/Env/hub_barracks_lv2" : "Hub/Env/hub_barracks_lv1";
                case BuildingType.Forge:          return "Hub/Env/hub_forge";
                case BuildingType.TrainingGround: return "Hub/Env/hub_training_ground";
                case BuildingType.Tavern:         return "Hub/Env/hub_tavern";
                default:
                    if (plotLvl >= 3) return "Hub/Env/hub_plot_lv3";
                    if (plotLvl == 2) return "Hub/Env/hub_plot_lv2";
                    return "Hub/Env/hub_plot_lv1";
            }
        }

        public static int GetUpgradeCostGold(BuildingType t, int currentLvl)
        {
            if (currentLvl >= 5) return 0;
            return (t == BuildingType.None ? 180 : 220) * currentLvl;
        }

        public static int GetUpgradeCostOre(BuildingType t, int currentLvl)
        {
            if (currentLvl >= 5) return 0;
            return (t == BuildingType.None ? 8 : 10) * currentLvl;
        }

        public static FloorConfig GetFloor(int num)
        {
            int idx = Mathf.Clamp(num - 1, 0, Floors.Length - 1);
            return Floors[idx];
        }
    }

    public static class PickMeUpSaveManager
    {
        private static PickMeUpSaveState _cached;
        public static string SavePath => Path.Combine(Application.persistentDataPath, "pickmeup_asteria_save.json");

        public static PickMeUpSaveState Current
        {
            get
            {
                if (_cached == null) LoadOrCreate();
                return _cached;
            }
        }

        public static PickMeUpSaveState LoadOrCreate()
        {
            if (File.Exists(SavePath))
            {
                try
                {
                    string json = File.ReadAllText(SavePath);
                    var loaded = JsonUtility.FromJson<PickMeUpSaveState>(json);
                    if (loaded != null && loaded.slots != null && loaded.slots.Count >= 6 && loaded.heroes != null && loaded.heroes.Count > 0)
                    {
                        _cached = loaded;
                        return _cached;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[PickMeUpSave] Corrupt save reset: " + e.Message);
                }
            }
            _cached = CreateDefaultState();
            Save();
            return _cached;
        }

        public static void ResetSave()
        {
            _cached = CreateDefaultState();
            Save();
        }

        public static void Save()
        {
            if (_cached == null) return;
            try
            {
                string json = JsonUtility.ToJson(_cached, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PickMeUpSave] Write error: " + e.Message);
            }
        }

        public static PickMeUpSaveState CreateDefaultState()
        {
            var s = new PickMeUpSaveState();
            // 8 slot presisi mengikuti kontur pulau terapung Townia (hub_island_base scaled 1.55x)
            s.slots = new List<IslandSlotData>
            {
                new IslandSlotData { slotId = 0, label = "Gerbang Utara",    posX =  0.00f, posY =  2.64f, building = BuildingType.TowerGate,      level = 1, plotLevel = 3, isCoreLocked = true },
                new IslandSlotData { slotId = 1, label = "Pelataran Tengah", posX =  0.00f, posY = -0.47f, building = BuildingType.SummonShrine,   level = 1, plotLevel = 3, isCoreLocked = false },
                new IslandSlotData { slotId = 2, label = "Sayap Barat Atas", posX = -3.75f, posY =  0.59f, building = BuildingType.Tavern,         level = 1, plotLevel = 2, isCoreLocked = false },
                new IslandSlotData { slotId = 3, label = "Sayap Timur Atas", posX =  3.78f, posY =  0.59f, building = BuildingType.Forge,          level = 1, plotLevel = 2, isCoreLocked = false },
                new IslandSlotData { slotId = 4, label = "Sayap Barat Bawah",posX = -4.14f, posY = -1.50f, building = BuildingType.Barracks,       level = 1, plotLevel = 1, isCoreLocked = false },
                new IslandSlotData { slotId = 5, label = "Sayap Timur Bawah",posX =  4.00f, posY = -1.58f, building = BuildingType.TrainingGround, level = 1, plotLevel = 1, isCoreLocked = false },
                new IslandSlotData { slotId = 6, label = "Plot Selatan Kiri",posX = -2.20f, posY = -2.74f, building = BuildingType.None,           level = 1, plotLevel = 1, isCoreLocked = false },
                new IslandSlotData { slotId = 7, label = "Plot Selatan Kanan",posX=  2.17f, posY = -2.74f, building = BuildingType.None,           level = 1, plotLevel = 1, isCoreLocked = false }
            };

            // Aether sebagai komandan pulau + 1 rekrutan awal (Garin 1* agar langsung terasa survival Pick Me Up & pemain bisa summon lagi!)
            var aether = InstantiateHero("aether", "Aether");
            aether.isAether = true;
            aether.inParty = true;
            s.heroes.Add(aether);

            var starterGarin = InstantiateHero("town_spear", "Garin");
            starterGarin.inParty = true;
            s.heroes.Add(starterGarin);

            return s;
        }

        public static HeroInstanceData InstantiateHero(string templateId, string customName = null)
        {
            if (!PickMeUpCatalog.Templates.TryGetValue(templateId, out HeroTemplateInfo tpl))
                tpl = PickMeUpCatalog.Templates["town_spear"];

            return new HeroInstanceData
            {
                uid = Guid.NewGuid().ToString("N").Substring(0, 8),
                templateId = tpl.id,
                displayName = string.IsNullOrEmpty(customName) ? tpl.defaultName : customName,
                role = tpl.role,
                rarity = tpl.rarity,
                level = 1,
                exp = 0,
                weaponTier = 0,
                armorTier = 0,
                baseMaxHp = tpl.baseHp,
                baseAtk = tpl.baseAtk,
                baseDef = tpl.baseDef,
                isAlive = true,
                isAether = tpl.id == "aether",
                inParty = false,
                kills = 0
            };
        }

        public static int GetBuildingLevel(BuildingType type)
        {
            int best = 0;
            foreach (var sl in Current.slots)
                if (sl.building == type && sl.level > best) best = sl.level;
            return best;
        }

        public static int GetBarracksCapacity()
        {
            int bLvl = GetBuildingLevel(BuildingType.Barracks);
            return bLvl <= 0 ? 4 : 4 + bLvl * 2;
        }

        public static int AliveHeroCount()
        {
            int c = 0;
            foreach (var h in Current.heroes) if (h.isAlive) c++;
            return c;
        }

        public static List<HeroInstanceData> GetPartyHeroes()
        {
            var list = new List<HeroInstanceData>();
            foreach (var h in Current.heroes)
                if (h.isAlive && h.inParty) list.Add(h);
            if (list.Count == 0)
            {
                foreach (var h in Current.heroes)
                    if (h.isAlive) { h.inParty = true; list.Add(h); break; }
            }
            return list;
        }
    }
}
