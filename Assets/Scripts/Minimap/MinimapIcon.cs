using UnityEngine;

namespace BornAfterTheEnd.Minimap
{
    public enum MinimapIconType
    {
        Player,
        Enemy,
        Boss,
        Portal,
        Chest,
        Checkpoint
    }

    /// <summary>
    /// Displays an unrotated pixel-art minimap icon on the dedicated 'Minimap' layer
    /// so only the Minimap and FullMap cameras can see it (Main Camera hides it).
    /// </summary>
    public class MinimapIcon : MonoBehaviour
    {
        [Header("Icon Settings")]
        [SerializeField] private MinimapIconType iconType = MinimapIconType.Enemy;
        [SerializeField] private Sprite iconSprite;
        [SerializeField] private Color iconColor = Color.white;
        [SerializeField] private float worldSize = 1.6f;
        [SerializeField] private Vector2 worldOffset = new Vector2(0f, 0.45f);
        [SerializeField] private bool hideWhenEnemyDead = true;

        private SpriteRenderer iconRenderer;
        private DemonEnemy cachedDemonEnemy;
        private bool missingLayerWarned;

        public MinimapIconType IconType => iconType;

        private void Awake()
        {
            cachedDemonEnemy = GetComponent<DemonEnemy>();
            EnsureIconChild();
            ApplyVisuals();
        }

        private void OnEnable()
        {
            EnsureIconChild();
            ApplyVisuals();
            if (iconRenderer != null)
                iconRenderer.enabled = true;
        }

        private void OnDisable()
        {
            if (iconRenderer != null)
                iconRenderer.enabled = false;
        }

        private void LateUpdate()
        {
            if (iconRenderer == null) return;

            if (LayerMask.NameToLayer(MinimapCamera.MinimapLayerName) < 0)
            {
                if (iconRenderer.enabled) iconRenderer.enabled = false;
                return;
            }

            if (hideWhenEnemyDead && cachedDemonEnemy != null && cachedDemonEnemy.IsDead)
            {
                if (iconRenderer.enabled)
                    iconRenderer.enabled = false;
                return;
            }

            // Keep icon upright and immune to parent flip or non-uniform scaling
            Transform iconTr = iconRenderer.transform;
            iconTr.rotation = Quaternion.identity;
            iconTr.position = transform.position + (Vector3)worldOffset;

            Vector3 pScale = transform.lossyScale;
            float invX = Mathf.Abs(pScale.x) > 0.001f ? 1f / Mathf.Abs(pScale.x) : 1f;
            float invY = Mathf.Abs(pScale.y) > 0.001f ? 1f / Mathf.Abs(pScale.y) : 1f;
            float baseScale = worldSize;
            if (iconRenderer.sprite != null)
            {
                float spriteUnits = iconRenderer.sprite.bounds.size.x;
                if (spriteUnits > 0.01f)
                    baseScale = worldSize / spriteUnits;
            }
            iconTr.localScale = new Vector3(baseScale * invX, baseScale * invY, 1f);
        }

        /// <summary>Updates icon type, sprite, tint, and world size from code or editor setup.</summary>
        public void Configure(MinimapIconType type, Sprite sprite, Color color, float size)
        {
            iconType = type;
            if (sprite != null) iconSprite = sprite;
            iconColor = color;
            worldSize = Mathf.Max(0.4f, size);
            EnsureIconChild();
            ApplyVisuals();
        }

        public void SetVisible(bool visible)
        {
            if (iconRenderer != null)
                iconRenderer.enabled = visible;
        }

        private void EnsureIconChild()
        {
            if (iconRenderer == null)
            {
                Transform existing = transform.Find("MinimapIcon_Sprite");
                if (existing != null)
                    iconRenderer = existing.GetComponent<SpriteRenderer>();
            }

            if (iconRenderer == null)
            {
                var iconGo = new GameObject("MinimapIcon_Sprite");
                iconGo.transform.SetParent(transform, false);
                iconRenderer = iconGo.AddComponent<SpriteRenderer>();
            }

            int mmLayer = LayerMask.NameToLayer(MinimapCamera.MinimapLayerName);
            if (mmLayer >= 0)
            {
                iconRenderer.gameObject.layer = mmLayer;
                iconRenderer.enabled = true;
            }
            else
            {
                iconRenderer.enabled = false;
                if (!missingLayerWarned)
                {
                    missingLayerWarned = true;
                    Debug.LogWarning("[MinimapIcon] Layer 'Minimap' is missing. Run 'Tools > Setup Minimap' in Unity Editor.");
                }
            }
        }

        private void ApplyVisuals()
        {
            if (iconRenderer == null) return;

            if (iconSprite == null)
                iconSprite = CreateFallbackIconSprite(iconType);

            iconRenderer.sprite = iconSprite;
            iconRenderer.color = iconColor;
            iconRenderer.sortingOrder = GetSortingOrderForType(iconType);
        }

        private static int GetSortingOrderForType(MinimapIconType type)
        {
            switch (type)
            {
                case MinimapIconType.Player: return 5000;
                case MinimapIconType.Boss: return 4900;
                case MinimapIconType.Portal: return 4850;
                case MinimapIconType.Checkpoint: return 4700;
                case MinimapIconType.Chest: return 4650;
                default: return 4600;
            }
        }

        private static Sprite CreateFallbackIconSprite(MinimapIconType type)
        {
            const int size = 16;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color fill = GetDefaultColor(type);
            Color border = new Color(0.06f, 0.04f, 0.10f, 1f);
            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(x - center) + Mathf.Abs(y - center);
                if (d <= center - 0.5f)
                    tex.SetPixel(x, y, d > center - 2.2f ? border : fill);
                else
                    tex.SetPixel(x, y, Color.clear);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        }

        public static Color GetDefaultColor(MinimapIconType type)
        {
            switch (type)
            {
                case MinimapIconType.Player: return new Color(0.35f, 0.94f, 1f, 1f);
                case MinimapIconType.Boss: return new Color(0.95f, 0.18f, 0.48f, 1f);
                case MinimapIconType.Portal: return new Color(0.68f, 0.30f, 1f, 1f);
                case MinimapIconType.Chest: return new Color(1f, 0.80f, 0.22f, 1f);
                case MinimapIconType.Checkpoint: return new Color(0.30f, 0.92f, 0.62f, 1f);
                default: return new Color(0.92f, 0.24f, 0.30f, 1f);
            }
        }
    }
}
