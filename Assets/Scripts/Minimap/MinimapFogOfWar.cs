using UnityEngine;

namespace BornAfterTheEnd.Minimap
{
    /// <summary>
    /// Simple grid-based Fog of War visible ONLY on the Minimap layer.
    /// Clears unexplored dark shroud around Aether as the player moves through the map.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class MinimapFogOfWar : MonoBehaviour
    {
        [Header("Fog Settings")]
        [SerializeField] private bool enableFog = true;
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 worldMin = new Vector2(-52f, -13f);
        [SerializeField] private Vector2 worldMax = new Vector2(52f, 13f);
        [SerializeField] private int gridWidth = 128;
        [SerializeField] private int gridHeight = 32;
        [SerializeField] private float revealRadius = 11.5f;
        [SerializeField] private Color fogColor = new Color(0.03f, 0.02f, 0.06f, 0.88f);

        private SpriteRenderer fogRenderer;
        private Texture2D fogTexture;
        private Color32[] pixels;
        private Color32 fogPixel;
        private Vector2 lastRevealPos = new Vector2(9999f, 9999f);

        private void Awake()
        {
            fogRenderer = GetComponent<SpriteRenderer>();
            FindTargetAndBounds();
            InitializeFogTexture();
        }

        private void OnDestroy()
        {
            if (fogTexture != null)
            {
                Destroy(fogTexture);
                fogTexture = null;
            }
        }

        private void Update()
        {
            if (fogRenderer == null) return;
            if (!enableFog || LayerMask.NameToLayer(MinimapCamera.MinimapLayerName) < 0)
            {
                if (fogRenderer.enabled) fogRenderer.enabled = false;
                return;
            }

            if (!fogRenderer.enabled) fogRenderer.enabled = true;

            if (target == null)
                FindTargetOnly();

            if (target == null) return;

            Vector2 pos = target.position;
            if ((pos - lastRevealPos).sqrMagnitude >= 0.16f)
            {
                lastRevealPos = pos;
                RevealAround(pos);
            }
        }

        public void SetEnabled(bool enabled)
        {
            enableFog = enabled;
            if (fogRenderer != null) fogRenderer.enabled = enabled;
        }

        private void FindTargetOnly()
        {
            GameObject p = GameObject.Find("Player_Aether") ?? GameObject.FindWithTag("Player");
            if (p != null) target = p.transform;
        }

        private void FindTargetAndBounds()
        {
            if (target == null) FindTargetOnly();

            GameObject ground = GameObject.Find("Courtyard_Ground");
            if (ground != null)
            {
                var sr = ground.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    Bounds b = sr.bounds;
                    worldMin = b.min;
                    worldMax = b.max;
                }
            }
        }

        private void InitializeFogTexture()
        {
            int mmLayer = LayerMask.NameToLayer(MinimapCamera.MinimapLayerName);
            if (mmLayer >= 0)
            {
                gameObject.layer = mmLayer;
            }
            else
            {
                if (fogRenderer != null) fogRenderer.enabled = false;
                return;
            }

            fogTexture = new Texture2D(gridWidth, gridHeight, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            fogPixel = fogColor;
            pixels = new Color32[gridWidth * gridHeight];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = fogPixel;

            fogTexture.SetPixels32(pixels);
            fogTexture.Apply(false);

            float sizeX = Mathf.Max(1f, worldMax.x - worldMin.x);
            float sizeY = Mathf.Max(1f, worldMax.y - worldMin.y);

            fogRenderer.sprite = Sprite.Create(
                fogTexture,
                new Rect(0, 0, gridWidth, gridHeight),
                new Vector2(0.5f, 0.5f),
                1f);
            fogRenderer.sortingOrder = 4750; // Above Ground & hidden enemies, below Player/Boss/Portal icons

            transform.position = new Vector3((worldMin.x + worldMax.x) * 0.5f, (worldMin.y + worldMax.y) * 0.5f, 0f);
            transform.rotation = Quaternion.identity;
            transform.localScale = new Vector3(sizeX / gridWidth, sizeY / gridHeight, 1f);

            if (target != null)
            {
                lastRevealPos = target.position;
                RevealAround(lastRevealPos);
            }
        }

        private void RevealAround(Vector2 worldPos)
        {
            if (fogTexture == null || pixels == null) return;

            float spanX = Mathf.Max(0.01f, worldMax.x - worldMin.x);
            float spanY = Mathf.Max(0.01f, worldMax.y - worldMin.y);

            float cx = ((worldPos.x - worldMin.x) / spanX) * gridWidth;
            float cy = ((worldPos.y - worldMin.y) / spanY) * gridHeight;
            float rx = (revealRadius / spanX) * gridWidth;
            float ry = (revealRadius / spanY) * gridHeight;

            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx));
            int maxX = Mathf.Min(gridWidth - 1, Mathf.CeilToInt(cx + rx));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry));
            int maxY = Mathf.Min(gridHeight - 1, Mathf.CeilToInt(cy + ry));

            bool dirty = false;
            float rxInv2 = 1f / Mathf.Max(0.01f, rx * rx);
            float ryInv2 = 1f / Mathf.Max(0.01f, ry * ry);

            for (int y = minY; y <= maxY; y++)
            {
                float dy = y - cy;
                float dyTerm = dy * dy * ryInv2;
                int rowOffset = y * gridWidth;

                for (int x = minX; x <= maxX; x++)
                {
                    int idx = rowOffset + x;
                    if (pixels[idx].a == 0) continue;

                    float dx = x - cx;
                    float distNorm = dx * dx * rxInv2 + dyTerm;
                    if (distNorm <= 1f)
                    {
                        byte targetAlpha = distNorm <= 0.68f
                            ? (byte)0
                            : (byte)Mathf.RoundToInt(Mathf.InverseLerp(0.68f, 1f, distNorm) * fogPixel.a * 0.55f);

                        if (targetAlpha < pixels[idx].a)
                        {
                            pixels[idx].a = targetAlpha;
                            dirty = true;
                        }
                    }
                }
            }

            if (dirty)
            {
                fogTexture.SetPixels32(pixels);
                fogTexture.Apply(false);
            }
        }
    }
}
