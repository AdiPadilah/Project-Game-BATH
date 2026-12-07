using System.Collections;
using UnityEngine;

/// <summary>
/// Helpers for 2.5D top-down jump animation feel: takeoff/apex/descent squash-stretch,
/// dynamic aerial pitch, 2D footprint overlap checks, and expanding jump shockwave rings.
/// </summary>
public static class PlayerJumpUtility
{
    private static Sprite cachedJumpRingSprite;

    /// <summary>
    /// Computes crisp squash/stretch scale and forward tilt for Aether's airborne body visual.
    /// </summary>
    public static void ComputeJumpVisualScaleAndTilt(
        float jumpVel,
        bool isAnticipating,
        int facingDir,
        Vector2 moveVel,
        out Vector3 scale,
        out float tiltDeg)
    {
        if (isAnticipating)
        {
            // Subtle natural knee-bend anticipation
            scale = new Vector3(1.09f, 0.90f, 1f);
            tiltDeg = 0f;
            return;
        }

        float sx;
        float sy;
        if (jumpVel > 1.1f)
        {
            float t = Mathf.Clamp01((jumpVel - 1.1f) / 4.4f);
            sx = Mathf.Lerp(1.02f, 0.94f, t);
            sy = Mathf.Lerp(0.98f, 1.07f, t);
        }
        else if (jumpVel >= -1.1f)
        {
            float apexBlend = 1f - Mathf.Abs(jumpVel) / 1.1f;
            sx = Mathf.Lerp(1.0f, 1.03f, apexBlend);
            sy = Mathf.Lerp(1.0f, 0.97f, apexBlend);
        }
        else
        {
            float t = Mathf.Clamp01((-jumpVel - 1.1f) / 4.8f);
            sx = Mathf.Lerp(1.0f, 0.95f, t);
            sy = Mathf.Lerp(1.0f, 1.05f, t);
        }

        scale = new Vector3(sx, sy, 1f);

        float horizBias = Mathf.Abs(moveVel.x) > 0.2f ? Mathf.Sign(moveVel.x) : (facingDir >= 0 ? 1f : -1f);
        float speedFactor = Mathf.Clamp01(moveVel.magnitude / 6.5f);
        tiltDeg = -horizBias * Mathf.Clamp(jumpVel * 0.45f, -3.0f, 3.5f) * Mathf.Lerp(0.45f, 1f, speedFactor);
    }

    /// <summary>Checks XY AABB intersection ignoring Z depth.</summary>
    public static bool CheckBoundsOverlap2D(Bounds a, Bounds b, float shrinkA = 0.05f)
    {
        float aMinX = a.min.x + shrinkA;
        float aMaxX = a.max.x - shrinkA;
        float aMinY = a.min.y + shrinkA;
        float aMaxY = a.max.y - shrinkA;

        if (aMaxX < aMinX) { float mid = (a.min.x + a.max.x) * 0.5f; aMinX = mid; aMaxX = mid; }
        if (aMaxY < aMinY) { float mid = (a.min.y + a.max.y) * 0.5f; aMinY = mid; aMaxY = mid; }

        return aMaxX >= b.min.x && aMinX <= b.max.x && aMaxY >= b.min.y && aMinY <= b.max.y;
    }

    /// <summary>
    /// Spawns a subtle expanding jump ring + directional foot dust puffs on takeoff or landing
    /// so vertical separation from the ground reads unmistakably in top-down view.
    /// </summary>
    public static void SpawnJumpImpactFX(
        MonoBehaviour host,
        Vector2 groundPos,
        float elevation,
        float strength,
        int sortOrder,
        bool isLanding)
    {
        if (host == null) return;

        Vector2 fxPos = groundPos + new Vector2(0f, elevation + 0.02f);

        // Light directional dust bursts at feet
        int dustCount = isLanding ? Mathf.RoundToInt(Mathf.Lerp(1f, 3f, strength)) : 1;
        float dustScale = isLanding ? Mathf.Lerp(0.75f, 1.05f, strength) : 0.72f;
        LocomotionJuiceUtility.SpawnFootDustCluster(host, fxPos, Vector2.left, dustCount, dustScale, 0.45f, sortOrder);
        LocomotionJuiceUtility.SpawnFootDustCluster(host, fxPos, Vector2.right, dustCount, dustScale, 0.45f, sortOrder);

        // Subtle shockwave ring on the takeoff/landing surface
        Sprite ringSpr = GetOrCreateJumpRingSprite();
        if (ringSpr == null) return;

        var ringGo = new GameObject(isLanding ? "VFX_LandRing" : "VFX_JumpRing");
        ringGo.transform.position = new Vector3(fxPos.x, fxPos.y, 0f);
        float baseW = isLanding ? Mathf.Lerp(0.70f, 1.02f, strength) : 0.68f;
        ringGo.transform.localScale = new Vector3(baseW * 0.55f, baseW * 0.24f, 1f);

        var sr = ringGo.AddComponent<SpriteRenderer>();
        sr.sprite = ringSpr;
        sr.color = isLanding
            ? new Color(0.76f, 0.64f, 0.96f, Mathf.Lerp(0.32f, 0.52f, strength))
            : new Color(0.68f, 0.52f, 0.95f, 0.36f);
        sr.sortingOrder = sortOrder - 1;

        host.StartCoroutine(AnimateRing(ringGo, sr, baseW, isLanding ? 0.24f : 0.20f));
    }

    private static IEnumerator AnimateRing(GameObject go, SpriteRenderer sr, float targetW, float duration)
    {
        float t = 0f;
        Color c = sr != null ? sr.color : Color.white;
        float startA = c.a;
        Vector3 startScale = go != null ? go.transform.localScale : Vector3.one;
        Vector3 endScale = new Vector3(targetW, targetW * 0.42f, 1f);

        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float easeOut = 1f - (1f - u) * (1f - u);
            if (go != null)
                go.transform.localScale = Vector3.Lerp(startScale, endScale, easeOut);
            if (sr != null)
            {
                c.a = Mathf.Lerp(startA, 0f, u);
                sr.color = c;
            }
            yield return null;
        }
        if (go != null) Object.Destroy(go);
    }

    private static Sprite GetOrCreateJumpRingSprite()
    {
        if (cachedJumpRingSprite != null) return cachedJumpRingSprite;

        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - center) / center;
            float dy = (y - center) / center;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            // Thin pixel ring between radius 0.68 and 0.94
            if (r >= 0.68f && r <= 0.94f)
            {
                float edge = 1f - Mathf.Abs(r - 0.81f) / 0.14f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge)));
            }
            else
            {
                tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply();
        cachedJumpRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedJumpRingSprite;
    }
}
