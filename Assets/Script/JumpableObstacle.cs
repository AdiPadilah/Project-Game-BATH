using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defines jumpable heights for scene obstacles and classifies existing props/enemies/walls
/// so Aether can cleanly leap over low/medium obstacles without clipping through tall pillars or staying stuck inside props.
/// </summary>
public class JumpableObstacle : MonoBehaviour
{
    public const float UnjumpableHeight = 999f;

    [Tooltip("Jump height needed to clear this object.")]
    [Min(0.1f)]
    [SerializeField] private float obstacleHeight = 0.40f;

    [Tooltip("Only enable on flat walkable platforms specifically designed to stand on top of.")]
    [SerializeField] private bool standableTop = false;

    public float ObstacleHeight => obstacleHeight;
    public bool StandableTop => standableTop;

    private struct CachedObstacleInfo
    {
        public float height;
        public bool standable;
        public bool slideOutOnOverlap;
        public bool isDynamicEntity;
        public SpriteRenderer spriteRenderer;
    }

    private static readonly Dictionary<int, CachedObstacleInfo> ObstacleCache = new Dictionary<int, CachedObstacleInfo>(128);

    /// <summary>Clears cached obstacle classifications (useful on scene reloads).</summary>
    public static void ClearCache()
    {
        ObstacleCache.Clear();
    }

    /// <summary>
    /// Resolves obstacle clearance height, whether it supports standing on top,
    /// whether Aether should smoothly slide clear on landing overlap, and current sorting order.
    /// </summary>
    public static void ResolveObstacle(
        Collider2D col,
        out float height,
        out bool standable,
        out bool slideOutOnOverlap,
        out int sortOrder)
    {
        height = UnjumpableHeight;
        standable = false;
        slideOutOnOverlap = false;
        sortOrder = -300;
        if (col == null) return;

        JumpableObstacle explicitComp = col.GetComponent<JumpableObstacle>();
        if (explicitComp != null)
        {
            height = explicitComp.obstacleHeight;
            standable = explicitComp.standableTop;
            slideOutOnOverlap = !explicitComp.standableTop;
            var srExplicit = col.GetComponent<SpriteRenderer>();
            sortOrder = srExplicit != null ? srExplicit.sortingOrder : Mathf.RoundToInt(-col.transform.position.y * 20f);
            return;
        }

        int id = col.GetInstanceID();
        if (!ObstacleCache.TryGetValue(id, out CachedObstacleInfo info))
        {
            info = BuildAutoClassification(col);
            if (!info.isDynamicEntity)
                ObstacleCache[id] = info;
        }

        height = info.height;
        standable = info.standable;
        slideOutOnOverlap = info.slideOutOnOverlap;
        sortOrder = info.spriteRenderer != null
            ? info.spriteRenderer.sortingOrder
            : Mathf.RoundToInt(-col.transform.position.y * 20f);
    }

    private static CachedObstacleInfo BuildAutoClassification(Collider2D col)
    {
        GameObject go = col.gameObject;
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        string lower = go.name.ToLowerInvariant();

        // 1. Dynamic enemies can be vaulted over cleanly (Boss stays taller than normal jump height)
        if (go.GetComponent<DemonEnemy>() != null || go.GetComponent<Enemy>() != null || go.GetComponent<BossAI>() != null)
        {
            bool isBoss = lower.Contains("boss") || lower.Contains("king") || lower.Contains("queen")
                          || go.layer == LayerMask.NameToLayer("Boss");
            return new CachedObstacleInfo
            {
                height = isBoss ? 1.20f : 0.50f,
                standable = false,
                slideOutOnOverlap = true,
                isDynamicEntity = true,
                spriteRenderer = sr
            };
        }

        // 2. Arena bounds, walls, cliffs, locked wave barriers, giant trees, and tall pillars/monuments -> solid (cannot jump through)
        int limitLayer = LayerMask.NameToLayer("Level_Limit");
        if ((limitLayer >= 0 && go.layer == limitLayer)
            || go.GetComponent<EnergiBarierEffect>() != null
            || lower.Contains("boundary")
            || lower.Contains("wall")
            || lower.Contains("cliff")
            || lower.Contains("abyss")
            || lower.Contains("river")
            || lower.Contains("portalarch")
            || lower.Contains("archcol")
            || lower.Contains("house")
            || lower.Contains("irongate")
            || lower.Contains("skulldoor")
            || lower.Contains("barier")
            || lower.Contains("barrier")
            || lower.Contains("tree")
            || lower.Contains("pillar")
            || lower.Contains("gargoyle")
            || lower.Contains("statue")
            || lower.Contains("crystal")
            || lower.Contains("banner"))
        {
            return new CachedObstacleInfo
            {
                height = UnjumpableHeight,
                standable = false,
                slideOutOnOverlap = false,
                isDynamicEntity = false,
                spriteRenderer = sr
            };
        }

        // 3. Medium stone/metal obstacles (~0.46u -> cleared by a full jump; slide smoothly off if landing short inside)
        if (lower.Contains("grave")
            || lower.Contains("parapet")
            || lower.Contains("brazier")
            || lower.Contains("torch")
            || lower.Contains("lantern")
            || lower.Contains("altar")
            || lower.Contains("table")
            || lower.Contains("bench")
            || lower.Contains("prop"))
        {
            return new CachedObstacleInfo
            {
                height = 0.46f,
                standable = false,
                slideOutOnOverlap = true,
                isDynamicEntity = false,
                spriteRenderer = sr
            };
        }

        // 4. Low solid boxes/barrels/chests/fences (~0.34u -> easy to hop over, slide clear if landing inside)
        if (lower.Contains("crate")
            || lower.Contains("barrel")
            || lower.Contains("chest")
            || lower.Contains("box")
            || lower.Contains("fence"))
        {
            return new CachedObstacleInfo
            {
                height = 0.34f,
                standable = false,
                slideOutOnOverlap = true,
                isDynamicEntity = false,
                spriteRenderer = sr
            };
        }

        // 5. Low ground scatter & foliage (~0.24u -> hop cleanly over without snagging)
        if (lower.Contains("bush")
            || lower.Contains("weed")
            || lower.Contains("plant")
            || lower.Contains("mush")
            || lower.Contains("rubble")
            || lower.Contains("bones")
            || lower.Contains("rock")
            || lower.Contains("stone"))
        {
            return new CachedObstacleInfo
            {
                height = 0.24f,
                standable = false,
                slideOutOnOverlap = false,
                isDynamicEntity = false,
                spriteRenderer = sr
            };
        }

        // 6. Fallback based on collider footprint size
        Bounds b = col.bounds;
        bool isLargeStructure = b.size.x >= 3.5f || b.size.y >= 3.5f;
        return new CachedObstacleInfo
        {
            height = isLargeStructure ? UnjumpableHeight : 0.42f,
            standable = false,
            slideOutOnOverlap = !isLargeStructure,
            isDynamicEntity = false,
            spriteRenderer = sr
        };
    }
}
