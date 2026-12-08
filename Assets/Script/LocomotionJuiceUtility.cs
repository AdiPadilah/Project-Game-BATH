using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Runtime state bag for procedural locomotion squash/stretch, stride bobbing, tilt, and foot dust.
/// </summary>
public struct LocomotionJuiceState
{
    public float stridePhase;
    public int prevStrideHalfCount;
    public Vector2 squashOffset;
    public float leanAngle;
    public float lastDustTime;
    public bool hasDustCooldownInit;
    public bool hasEmittedBrakeDust;
    public bool wasMovingInput;
    public int strideFootSide;
    public bool active;

    public void AddSquash(float squashX, float squashY)
    {
        squashOffset.x = Mathf.Clamp(squashOffset.x + squashX, -0.16f, 0.18f);
        squashOffset.y = Mathf.Clamp(squashOffset.y + squashY, -0.16f, 0.18f);
    }

    public void ClearStrideAndTriggers()
    {
        stridePhase = 0f;
        prevStrideHalfCount = 0;
        wasMovingInput = false;
        hasEmittedBrakeDust = false;
    }

    public void ResetVisuals()
    {
        squashOffset = Vector2.zero;
        leanAngle = 0f;
        active = false;
    }
}

/// <summary>
/// Shared helpers for exponential locomotion velocity smoothing, procedural
/// squash/stretch + stride waveforms, and lightweight pixel-art foot dust puffs.
/// </summary>
public static class LocomotionJuiceUtility
{
    private static Sprite cachedDustSprite;
    private static Sprite cachedLongSwordCrescentSprite;

    /// <summary>
    /// Snaps any input or facing vector strictly to one of the 4 cardinal directions
    /// (Up, Down, Left, Right), preserving the active axis during diagonal ambiguity.
    /// </summary>
    public static Vector2 SnapToCardinal4(Vector2 dir, Vector2 currentCardinal, int fallbackFacingSign)
    {
        float absX = Mathf.Abs(dir.x);
        float absY = Mathf.Abs(dir.y);
        if (absX < 0.05f && absY < 0.05f)
        {
            float cx = Mathf.Abs(currentCardinal.x);
            float cy = Mathf.Abs(currentCardinal.y);
            if (cy > cx && cy > 0.1f)
                return new Vector2(0f, Mathf.Sign(currentCardinal.y));
            if (cx > 0.1f)
                return new Vector2(Mathf.Sign(currentCardinal.x), 0f);
            return fallbackFacingSign >= 0 ? Vector2.right : Vector2.left;
        }

        if (absY > absX + 0.05f)
            return new Vector2(0f, Mathf.Sign(dir.y));
        if (absX > absY + 0.05f)
            return new Vector2(Mathf.Sign(dir.x), 0f);

        if (Mathf.Abs(currentCardinal.y) > 0.5f && Mathf.Sign(currentCardinal.y) == Mathf.Sign(dir.y))
            return new Vector2(0f, Mathf.Sign(dir.y));
        if (Mathf.Abs(currentCardinal.x) > 0.5f && Mathf.Sign(currentCardinal.x) == Mathf.Sign(dir.x))
            return new Vector2(Mathf.Sign(dir.x), 0f);
        return new Vector2(0f, Mathf.Sign(dir.y));
    }

    /// <summary>
    /// Computes the world-space hitbox center, oriented box size, and rotation angle for a
    /// 4-directional Long Sword basic attack so reach extends forward cleanly from character torso.
    /// </summary>
    public static void ComputeLongSwordAttackFrame(
        Vector2 originPos,
        Vector2 cardinalDir,
        float forwardOffset,
        float bladeLength,
        float bladeWidth,
        bool isFinisher,
        out Vector2 hitboxCenter,
        out Vector2 boxSize,
        out float angleDeg)
    {
        Vector2 dir = SnapToCardinal4(cardinalDir, cardinalDir, 1);
        float reachScale = isFinisher ? 1.18f : 1.0f;
        float anchorY = dir.y < -0.5f ? 0.36f : (dir.y > 0.5f ? 0.56f : 0.52f);

        hitboxCenter = originPos + new Vector2(0f, anchorY) + dir * (forwardOffset * reachScale);
        boxSize = new Vector2(Mathf.Max(1.0f, bladeLength) * reachScale, Mathf.Max(0.8f, bladeWidth) * reachScale);
        angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// Places and rotates a scene AttackPoint transform cleanly in world space (immune to negative parent flip scale).
    /// </summary>
    public static void UpdateAttackPointTransform(Transform attackPoint, Vector2 worldCenter, float angleDeg)
    {
        if (attackPoint == null) return;
        attackPoint.position = new Vector3(worldCenter.x, worldCenter.y, 0f);
        attackPoint.rotation = Quaternion.Euler(0f, 0f, angleDeg);
    }

    /// <summary>
    /// Draws a Scene-view wireframe gizmo showing the 4-directional Long Sword hitbox and AttackPoint.
    /// </summary>
    public static void DrawLongSwordHitboxGizmo(
        Vector2 originPos,
        Vector2 cardinalDir,
        float forwardOffset,
        float bladeLength,
        float bladeWidth,
        bool isFinisher)
    {
        ComputeLongSwordAttackFrame(
            originPos, cardinalDir, forwardOffset, bladeLength, bladeWidth, isFinisher,
            out Vector2 center, out Vector2 size, out float angleDeg);

        Matrix4x4 prev = Gizmos.matrix;
        Gizmos.color = new Color(0.82f, 0.32f, 1f, 0.9f);
        Gizmos.matrix = Matrix4x4.TRS(new Vector3(center.x, center.y, 0f), Quaternion.Euler(0f, 0f, angleDeg), Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, size.y, 0.05f));
        Gizmos.matrix = prev;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, 0.16f);
    }

    /// <summary>
    /// Loads or generates the purple Long Sword crescent slash sprite cleanly.
    /// </summary>
    public static Sprite GetOrCreateLongSwordCrescentSprite()
    {
        if (cachedLongSwordCrescentSprite != null) return cachedLongSwordCrescentSprite;

        cachedLongSwordCrescentSprite = Resources.Load<Sprite>("Stage1/VFX/vfx_crescent");
        if (cachedLongSwordCrescentSprite != null) return cachedLongSwordCrescentSprite;

        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
        {
            float nx = (x - 31.5f) / 31.5f;
            float ny = (y - 31.5f) / 31.5f;
            float r1 = Mathf.Sqrt(nx * nx + ny * ny);
            float r2 = Mathf.Sqrt((nx + 0.35f) * (nx + 0.35f) + ny * ny);
            float mask = (r1 < 0.92f && r2 > 0.62f && nx > -0.15f)
                ? Mathf.Clamp01((0.92f - r1) * 4f) * Mathf.Clamp01((r2 - 0.62f) * 4f)
                : 0f;
            tex.SetPixel(x, y, new Color(0.85f, 0.55f, 1f, mask));
        }
        tex.Apply();
        cachedLongSwordCrescentSprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 48f);
        return cachedLongSwordCrescentSprite;
    }

    /// <summary>
    /// Spawns an oriented Long Sword crescent slash aligned strictly with the 4-cardinal swing direction.
    /// </summary>
    public static void SpawnLongSwordSlashVFX(
        MonoBehaviour host,
        Sprite preferredCrescent,
        Vector2 originPos,
        Vector2 cardinalDir,
        int comboStep,
        float forwardOffset,
        float bladeLength,
        int playerSortOrder)
    {
        if (host == null) return;
        Sprite spr = preferredCrescent != null ? preferredCrescent : GetOrCreateLongSwordCrescentSprite();
        if (spr == null) return;

        Vector2 dir = SnapToCardinal4(cardinalDir, cardinalDir, 1);
        float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float anchorY = dir.y < -0.5f ? 0.36f : (dir.y > 0.5f ? 0.56f : 0.52f);
        bool isFinisher = comboStep >= 3;
        float reachScale = isFinisher ? 1.18f : 1.0f;

        Vector2 vfxOrigin = originPos + new Vector2(0f, anchorY) + dir * (forwardOffset * 0.88f * reachScale);
        float baseScale = Mathf.Clamp(bladeLength / 2.20f, 1.38f, 2.25f) * reachScale;
        Vector3 startScale = new Vector3(baseScale * 1.15f, baseScale * 0.92f, 1f);

        GameObject arc = new GameObject("VFX_LongSwordSlash");
        arc.transform.position = new Vector3(vfxOrigin.x, vfxOrigin.y, 0f);
        arc.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
        arc.transform.localScale = startScale;

        SpriteRenderer sr = arc.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.flipY = (comboStep == 2);
        sr.color = isFinisher ? new Color(1f, 0.88f, 1f, 0.88f) : new Color(0.95f, 0.82f, 1f, 0.78f);
        // Upward attacks swing behind the character in 2.5D depth; downward & horizontal swing cleanly in front
        sr.sortingOrder = dir.y > 0.5f ? playerSortOrder - 1 : playerSortOrder + 2;

        host.StartCoroutine(FadeAndSweepLongSwordSlash(arc, sr, dir, startScale, isFinisher ? 0.28f : 0.22f));
    }

    private static IEnumerator FadeAndSweepLongSwordSlash(
        GameObject go,
        SpriteRenderer sr,
        Vector2 swingDir,
        Vector3 startScale,
        float duration)
    {
        float t = 0f;
        Color c = sr != null ? sr.color : Color.white;
        float startA = c.a;
        Vector3 startPos = go != null ? go.transform.position : Vector3.zero;
        Vector3 endPos = startPos + (Vector3)(swingDir * 0.28f);

        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float easeOut = 1f - (1f - u) * (1f - u);
            if (go != null)
            {
                go.transform.position = Vector3.Lerp(startPos, endPos, easeOut);
                go.transform.localScale = startScale * Mathf.Lerp(0.92f, 1.14f, easeOut);
            }
            if (sr != null)
            {
                c.a = Mathf.Lerp(startA, 0f, Mathf.Pow(u, 1.35f));
                sr.color = c;
            }
            yield return null;
        }
        if (go != null) UnityEngine.Object.Destroy(go);
    }

    /// <summary>
    /// Frame-rate independent exponential smoothing factor (ease-out response).
    /// </summary>
    public static float ExpFactor(float rate, float deltaTime)
    {
        return 1f - Mathf.Exp(-Mathf.Max(0f, rate) * Mathf.Max(0f, deltaTime));
    }

    /// <summary>
    /// Smoothly accelerates toward input velocity using an ease-out curve, applies agile
    /// turnaround damping on direction reversals, and applies friction deceleration on release.
    /// </summary>
    public static Vector2 StepSmoothVelocity(
        Vector2 currentVelocity,
        Vector2 moveInput,
        float targetSpeed,
        float accelRate,
        float decelRate,
        float turnaroundRate,
        float deltaTime)
    {
        bool hasInput = moveInput.sqrMagnitude > 0.01f;
        Vector2 normInput = hasInput && moveInput.sqrMagnitude > 1.0001f ? moveInput.normalized : moveInput;
        Vector2 targetVel = hasInput ? normInput * targetSpeed : Vector2.zero;

        float rate;
        if (hasInput)
        {
            bool reversing = currentVelocity.sqrMagnitude > 0.12f
                             && Vector2.Dot(currentVelocity.normalized, normInput) < -0.25f;
            rate = reversing ? turnaroundRate : accelRate;
        }
        else
        {
            rate = decelRate;
        }

        Vector2 next = Vector2.Lerp(currentVelocity, targetVel, ExpFactor(rate, deltaTime));
        if (!hasInput && next.sqrMagnitude < 0.0025f)
            next = Vector2.zero;
        return next;
    }

    /// <summary>
    /// Advances stride phase synced to velocity, emits footstep callbacks, applies impact/turn/brake
    /// squash impulses, and spawns pixel-art foot dust puffs cleanly.
    /// </summary>
    public static void StepStrideAndDust(
        ref LocomotionJuiceState state,
        MonoBehaviour host,
        Vector2 footPos,
        Vector2 moveInput,
        Vector2 smoothVelocity,
        float moveSpeed,
        float walkSpeedMultiplier,
        bool walking,
        float dustCooldown,
        int baseSortingOrder,
        Action<bool> onFootstep)
    {
        bool hasInput = moveInput.sqrMagnitude > 0.01f;
        Vector2 normInput = hasInput ? moveInput.normalized : Vector2.zero;
        float speedNorm = moveSpeed > 0.01f ? Mathf.Clamp01(smoothVelocity.magnitude / moveSpeed) : 0f;
        bool dustReady = !state.hasDustCooldownInit || (Time.time - state.lastDustTime >= dustCooldown);

        // 1. Initial launch burst + push-off squash
        if (!state.wasMovingInput && hasInput && !walking && speedNorm < 0.48f)
        {
            state.AddSquash(0.11f, -0.10f);
            state.stridePhase = Mathf.PI * 0.65f;
            state.prevStrideHalfCount = 0;
            if (dustReady)
            {
                state.hasDustCooldownInit = true;
                state.lastDustTime = Time.time;
                SpawnFootDustCluster(host, footPos, -normInput, 2, 0.85f, 0.52f, baseSortingOrder - 1);
            }
        }

        // 2. Sharp turnaround / cutback skid dust + compression squash
        if (hasInput && smoothVelocity.sqrMagnitude > Mathf.Pow(moveSpeed * 0.42f, 2f))
        {
            Vector2 velDir = smoothVelocity.normalized;
            dustReady = !state.hasDustCooldownInit || (Time.time - state.lastDustTime >= dustCooldown);
            if (Vector2.Dot(velDir, normInput) < -0.30f && dustReady)
            {
                state.hasDustCooldownInit = true;
                state.lastDustTime = Time.time;
                state.AddSquash(0.13f, -0.11f);
                SpawnFootDustCluster(host, footPos, velDir, 3, 0.95f, 0.60f, baseSortingOrder + 1);
            }
        }

        // 3. Smooth braking puff when releasing movement keys from high speed
        if (hasInput)
        {
            state.hasEmittedBrakeDust = false;
        }
        else if (state.wasMovingInput && speedNorm > 0.52f && !state.hasEmittedBrakeDust)
        {
            state.hasEmittedBrakeDust = true;
            state.AddSquash(0.075f, -0.065f);
            if (smoothVelocity.sqrMagnitude > 0.01f)
                SpawnFootDustCluster(host, footPos, smoothVelocity.normalized, 1, 0.72f, 0.42f, baseSortingOrder + 1);
        }

        state.wasMovingInput = hasInput;

        // 4. Velocity-synced footstep cycle (Walk = 0.60s / 2 steps, Run = 0.50s / 2 steps)
        if (speedNorm <= 0.06f && !hasInput)
        {
            state.stridePhase = 0f;
            state.prevStrideHalfCount = 0;
            return;
        }

        if (speedNorm > 0.08f)
        {
            float cycleDuration = walking ? 0.60f : 0.50f;
            float cadence = walking
                ? Mathf.Clamp(speedNorm / Mathf.Max(0.1f, walkSpeedMultiplier), 0.35f, 1.15f)
                : Mathf.Clamp(speedNorm, 0.35f, 1.12f);
            state.stridePhase += (2f * Mathf.PI / cycleDuration) * cadence * Time.deltaTime;

            int halfCount = Mathf.FloorToInt(state.stridePhase / Mathf.PI);
            if (halfCount > state.prevStrideHalfCount)
            {
                state.prevStrideHalfCount = halfCount;
                state.strideFootSide = state.strideFootSide <= 0 ? 1 : -1;
                onFootstep?.Invoke(walking);
                // Saat berjalan tenang, kurangi squash agar karakter tetap ramping dan tidak bergoyang melebar seperti pinguin
                state.AddSquash(walking ? 0.008f : 0.048f, walking ? -0.008f : -0.042f);

                if (!walking && speedNorm > 0.52f && smoothVelocity.sqrMagnitude > 0.01f)
                {
                    Vector2 velDir = smoothVelocity.normalized;
                    Vector2 sideOffset = new Vector2(-velDir.y, velDir.x) * (0.12f * state.strideFootSide);
                    SpawnFootDustCluster(host, footPos + sideOffset, -velDir, 1, 0.62f, 0.38f, baseSortingOrder - 1);
                }
            }
        }
    }

    /// <summary>
    /// Evaluates decayed spring squash/stretch, velocity-based body tilt, and stride-synced bobbing.
    /// </summary>
    public static void EvaluateTransformJuice(
        ref LocomotionJuiceState state,
        Vector2 smoothVelocity,
        float moveSpeed,
        float maxLeanAngle,
        float strideBobScaleX,
        float strideBobScaleY,
        float squashSpringRate,
        float deltaTime,
        out float outScaleX,
        out float outScaleY,
        out float outLeanDeg,
        out float outStrideLift,
        out float outBobBlend)
    {
        float speedNorm = moveSpeed > 0.01f ? Mathf.Clamp01(smoothVelocity.magnitude / moveSpeed) : 0f;

        state.squashOffset *= Mathf.Exp(-squashSpringRate * deltaTime);

        // Hanya miringkan tubuh saat benar-benar berlari cepat ke samping; saat jalan pelan tubuh tetap tegak natural
        float runLeanWeight = Mathf.InverseLerp(0.54f, 0.92f, speedNorm);
        float vxNorm = moveSpeed > 0.01f ? Mathf.Clamp(smoothVelocity.x / moveSpeed, -1f, 1f) : 0f;
        float targetLean = -vxNorm * maxLeanAngle * runLeanWeight;
        state.leanAngle = Mathf.Lerp(state.leanAngle, targetLean, ExpFactor(14f, deltaTime));

        outBobBlend = Mathf.InverseLerp(0.10f, 0.72f, speedNorm);
        outStrideLift = Mathf.Abs(Mathf.Sin(state.stridePhase));
        float bobWave = (outStrideLift - 0.38f) * outBobBlend;

        // Jangan melebarkan sumbu X saat jalan santai agar siluet mantel tidak melebar-mengecil kaku
        float walkWidthAtten = Mathf.Lerp(0.22f, 1.0f, runLeanWeight);
        outScaleX = Mathf.Clamp(1f + state.squashOffset.x - bobWave * strideBobScaleX * walkWidthAtten, 0.90f, 1.12f);
        outScaleY = Mathf.Clamp(1f + state.squashOffset.y + bobWave * strideBobScaleY * Mathf.Lerp(0.42f, 1.0f, runLeanWeight), 0.90f, 1.12f);
        outLeanDeg = state.leanAngle;
        state.active = true;
    }

    /// <summary>
    /// Returns a cached 16x16 crisp pixel-art dust puff sprite.
    /// </summary>
    public static Sprite GetOrCreateDustPuffSprite()
    {
        if (cachedDustSprite != null) return cachedDustSprite;

        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x - 7.5f) / 6.2f;
            float ny = (y - 7.5f) / 5.4f;
            float dMain = Mathf.Sqrt(nx * nx + ny * ny);
            float dL = Mathf.Sqrt((nx + 0.42f) * (nx + 0.42f) + (ny + 0.15f) * (ny + 0.15f));
            float dR = Mathf.Sqrt((nx - 0.38f) * (nx - 0.38f) + (ny - 0.12f) * (ny - 0.12f));
            float density = Mathf.Max(
                Mathf.Clamp01(1f - dMain),
                Mathf.Max(Mathf.Clamp01(0.85f - dL), Mathf.Clamp01(0.85f - dR)));
            float a = Mathf.Clamp01(density * 1.15f);
            Color col = Color.Lerp(
                new Color(0.46f, 0.42f, 0.56f, a),
                new Color(0.80f, 0.76f, 0.88f, a),
                density);
            tex.SetPixel(x, y, col);
        }
        tex.Apply();
        cachedDustSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return cachedDustSprite;
    }

    /// <summary>
    /// Spawns lightweight drifting foot-dust puffs at the specified ground position.
    /// </summary>
    public static void SpawnFootDustCluster(
        MonoBehaviour coroutineHost,
        Vector2 footPos,
        Vector2 driftDir,
        int count,
        float baseScale,
        float alpha,
        int sortingOrder)
    {
        if (coroutineHost == null) return;
        Sprite spr = GetOrCreateDustPuffSprite();
        if (spr == null) return;

        Vector2 dir = driftDir.sqrMagnitude > 0.001f ? driftDir.normalized : Vector2.left;
        Vector2 perp = new Vector2(-dir.y, dir.x);

        for (int i = 0; i < count; i++)
        {
            float spread = (count > 1) ? UnityEngine.Random.Range(-0.16f, 0.16f) : 0f;
            Vector2 spawnPos = footPos + dir * UnityEngine.Random.Range(-0.04f, 0.10f) + perp * spread;
            Vector2 velocity = (dir * UnityEngine.Random.Range(0.7f, 1.4f))
                             + (perp * UnityEngine.Random.Range(-0.35f, 0.35f))
                             + new Vector2(0f, UnityEngine.Random.Range(0.35f, 0.65f));
            float puffScale = baseScale * UnityEngine.Random.Range(0.80f, 1.20f);
            float life = UnityEngine.Random.Range(0.24f, 0.34f);

            var puffGo = new GameObject("VFX_FootDust");
            puffGo.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
            puffGo.transform.localScale = Vector3.one * puffScale;
            var sr = puffGo.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = new Color(0.84f, 0.80f, 0.92f, alpha);
            sr.sortingOrder = sortingOrder;
            coroutineHost.StartCoroutine(FadeAndDriftDust(puffGo, sr, velocity, puffScale, life));
        }
    }

    private static IEnumerator FadeAndDriftDust(
        GameObject go,
        SpriteRenderer sr,
        Vector2 velocity,
        float startScale,
        float duration)
    {
        float t = 0f;
        Color c = sr != null ? sr.color : Color.white;
        float startA = c.a;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float easeOut = 1f - (1f - u) * (1f - u);
            if (go != null)
            {
                go.transform.position += (Vector3)(velocity * (1f - easeOut * 0.72f) * Time.deltaTime);
                float curScale = startScale * Mathf.Lerp(0.85f, 1.48f, easeOut);
                go.transform.localScale = Vector3.one * curScale;
            }
            if (sr != null)
            {
                c.a = Mathf.Lerp(startA, 0f, u);
                sr.color = c;
            }
            yield return null;
        }
        if (go != null) UnityEngine.Object.Destroy(go);
    }
}
