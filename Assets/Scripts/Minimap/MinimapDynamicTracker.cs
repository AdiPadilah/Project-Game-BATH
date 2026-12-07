using UnityEngine;

namespace BornAfterTheEnd.Minimap
{
    /// <summary>
    /// Automatically attaches MinimapIcon components to dynamically spawned enemies,
    /// bosses, portals, chests, and checkpoints at runtime without modifying existing scripts.
    /// </summary>
    public class MinimapDynamicTracker : MonoBehaviour
    {
        [Header("Icon Sprites (auto-wired by Tools > Setup Minimap)")]
        [SerializeField] private Sprite playerSprite;
        [SerializeField] private Sprite enemySprite;
        [SerializeField] private Sprite bossSprite;
        [SerializeField] private Sprite portalSprite;
        [SerializeField] private Sprite chestSprite;
        [SerializeField] private Sprite checkpointSprite;

        [Header("Scan Settings")]
        [SerializeField] private float scanInterval = 0.45f;

        private float scanTimer;

        private void Start()
        {
            ScanAndAttachIcons();
        }

        private void Update()
        {
            scanTimer += Time.deltaTime;
            if (scanTimer >= scanInterval)
            {
                scanTimer = 0f;
                ScanAndAttachIcons();
            }
        }

        public void SetSprites(Sprite player, Sprite enemy, Sprite boss, Sprite portal, Sprite chest, Sprite checkpoint)
        {
            playerSprite = player;
            enemySprite = enemy;
            bossSprite = boss;
            portalSprite = portal;
            chestSprite = chest;
            checkpointSprite = checkpoint;
        }

        public void ScanAndAttachIcons()
        {
            // 1. Player (Aether)
            GameObject player = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
            if (player != null && player.GetComponent<MinimapIcon>() == null)
            {
                var icon = player.AddComponent<MinimapIcon>();
                icon.Configure(MinimapIconType.Player, playerSprite, Color.white, 1.65f);
            }

            // 2. Runtime-spawned DemonEnemy instances (Skeletons, Guards, King Demon Slime Boss)
            DemonEnemy[] enemies = FindObjectsOfType<DemonEnemy>();
            foreach (var enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                if (enemy.GetComponent<MinimapIcon>() != null) continue;

                string lowerName = enemy.gameObject.name.ToLowerInvariant();
                bool isBoss = lowerName.Contains("boss") || lowerName.Contains("king") || lowerName.Contains("queen");
                var icon = enemy.gameObject.AddComponent<MinimapIcon>();
                if (isBoss)
                    icon.Configure(MinimapIconType.Boss, bossSprite, Color.white, 2.4f);
                else
                    icon.Configure(MinimapIconType.Enemy, enemySprite, Color.white, 1.25f);
            }

            // 3. Optional Entity-based BossAI / Enemy objects (e.g. GamePlay.unity)
            BossAI[] bosses = FindObjectsOfType<BossAI>();
            foreach (var b in bosses)
            {
                if (b != null && b.GetComponent<MinimapIcon>() == null)
                    b.gameObject.AddComponent<MinimapIcon>().Configure(MinimapIconType.Boss, bossSprite, Color.white, 2.4f);
            }

            // 4. Energy barriers / checkpoints spawned at runtime
            EnergiBarierEffect[] barriers = FindObjectsOfType<EnergiBarierEffect>();
            foreach (var barrier in barriers)
            {
                if (barrier != null && barrier.GetComponent<MinimapIcon>() == null)
                    barrier.gameObject.AddComponent<MinimapIcon>().Configure(MinimapIconType.Checkpoint, checkpointSprite, Color.white, 1.45f);
            }
        }
    }
}
