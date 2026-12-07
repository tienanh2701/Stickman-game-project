using UnityEngine;

namespace StickmanGame.VFX
{
    /// <summary>
    /// Dark Kiva Ultimate (Dash + I) crimson VFX controller:
    /// 1) Expanding crimson Dark Kiva bat-crest seal ring (FX_DarkKivaRedRing) + crimson flash pulse across the map.
    /// 2) Reusable per-enemy crimson contour outline + 4 pre-generated procedural contour-hugging thin crimson
    ///    lightning sprite frames that cycle/jitter smoothly while immobilized (zero per-frame heap allocations).
    /// </summary>
    public class DarkKivaFreezeVfx : MonoBehaviour
    {
        private enum VfxMode
        {
            None = 0,
            ExpandingRing = 1,
            EnemyBind = 2
        }

        private const string RingResourcePath = "Combat/FX_DarkKivaRedRing";
        private const float RingDuration = 0.92f;
        private const float RingStartScale = 0.35f;
        private const float RingEndScale = 8.2f;
        private const float RingRotationSpeed = 52f;
        private const float FlashDuration = 0.30f;

        private const int OutlineCount = 4;
        private const float OutlineOffset = 0.055f;

        private const int LightningFrameCount = 4;
        private const float LightningFrameInterval = 0.065f;
        private const int LightningTexSize = 128;
        private const float LightningPixelsPerUnit = 100f;
        private const float ContourRadiusX = 0.37f;
        private const float ContourRadiusY = 0.42f;
        // World-space span of the procedural contour ellipse inside the 128x128 @ 100 PPU sprite
        private const float ContourWorldSpanX = (LightningTexSize / LightningPixelsPerUnit) * (ContourRadiusX * 2f);
        private const float ContourWorldSpanY = (LightningTexSize / LightningPixelsPerUnit) * (ContourRadiusY * 2f);

        private static readonly Vector2[] OutlineDirections =
        {
            new Vector2(1f, 0f),
            new Vector2(-1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(0f, -1f)
        };

        private static readonly Color CrimsonOutlineColor = new Color(1.0f, 0.10f, 0.14f, 0.92f);
        private static readonly Color FlashColor = new Color(1.0f, 0.14f, 0.18f, 0.72f);

        private static Sprite cachedRingSprite;
        private static Sprite cachedFlashSprite;
        private static Sprite[] cachedContourLightningFrames;
        private static Material cachedOutlineMaterial;

        private VfxMode mode = VfxMode.None;

        // Expanding ring state
        private Transform ringTransform;
        private SpriteRenderer ringRenderer;
        private Transform flashTransform;
        private SpriteRenderer flashRenderer;
        private float ringElapsed;

        // Enemy bind state (reusable, zero per-frame allocations)
        private SpriteRenderer targetSpriteRenderer;
        private SpriteRenderer[] outlineRenderers;
        private Transform[] outlineTransforms;
        private SpriteRenderer lightningRenderer;
        private Transform lightningTransform;
        private int lightningFrameIndex;
        private int lightningCycleCount;
        private float lightningNextFrameTime;
        private bool bindInitialized;
        private bool bindActive;
        private float bindAutoExpireTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedRingSprite = null;
            cachedFlashSprite = null;
            cachedContourLightningFrames = null;
            cachedOutlineMaterial = null;
        }

        /// <summary>
        /// Spawns the crimson Dark Kiva energy ring centered at origin, expanding smoothly across the map.
        /// </summary>
        public static DarkKivaFreezeVfx SpawnExpandingRing(Vector3 origin)
        {
            GameObject go = new GameObject("DarkKivaCrimsonRingVfx");
            go.transform.position = origin;
            DarkKivaFreezeVfx vfx = go.AddComponent<DarkKivaFreezeVfx>();
            vfx.InitializeExpandingRing();
            return vfx;
        }

        /// <summary>
        /// Activates the crimson contour outline + multi-frame contour-hugging red lightning on an immobilized enemy.
        /// </summary>
        public static void ApplyEnemyBind(GameObject enemyObj, SpriteRenderer targetRenderer, float autoExpireDuration = 0f)
        {
            if (enemyObj == null) return;

            DarkKivaFreezeVfx bind = enemyObj.GetComponent<DarkKivaFreezeVfx>();
            if (bind == null)
            {
                bind = enemyObj.AddComponent<DarkKivaFreezeVfx>();
            }
            bind.ActivateEnemyBind(targetRenderer, autoExpireDuration);
        }

        /// <summary>
        /// Cleanly disables the crimson outline + contour-hugging red lightning on an enemy.
        /// </summary>
        public static void ClearEnemyBind(GameObject enemyObj)
        {
            if (enemyObj == null) return;
            DarkKivaFreezeVfx bind = enemyObj.GetComponent<DarkKivaFreezeVfx>();
            if (bind != null)
            {
                bind.DeactivateEnemyBind();
            }
        }

        private void InitializeExpandingRing()
        {
            mode = VfxMode.ExpandingRing;
            ringElapsed = 0f;

            GameObject ringObj = new GameObject("CrimsonRingWave");
            ringTransform = ringObj.transform;
            ringTransform.SetParent(transform, false);
            ringTransform.localPosition = Vector3.zero;
            ringTransform.localScale = new Vector3(RingStartScale, RingStartScale, 1f);

            ringRenderer = ringObj.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = GetOrLoadRingSprite();
            ringRenderer.color = Color.white;
            ringRenderer.sortingOrder = 18;

            GameObject flashObj = new GameObject("CrimsonFlashPulse");
            flashTransform = flashObj.transform;
            flashTransform.SetParent(transform, false);
            flashTransform.localPosition = Vector3.zero;
            flashTransform.localScale = new Vector3(1.2f, 1.2f, 1f);

            flashRenderer = flashObj.AddComponent<SpriteRenderer>();
            flashRenderer.sprite = GetOrCreateFlashSprite();
            flashRenderer.color = FlashColor;
            flashRenderer.sortingOrder = 17;
        }

        private void ActivateEnemyBind(SpriteRenderer targetRenderer, float autoExpireDuration)
        {
            mode = VfxMode.EnemyBind;
            targetSpriteRenderer = targetRenderer != null ? targetRenderer : GetComponentInChildren<SpriteRenderer>();
            EnsureBindVisuals();

            bindActive = true;
            bindAutoExpireTime = autoExpireDuration > 0f ? Time.time + autoExpireDuration : 0f;

            // Desynchronize starting frame across simultaneously frozen enemies
            lightningFrameIndex = Random.Range(0, LightningFrameCount);
            lightningCycleCount = 0;
            lightningNextFrameTime = Time.time + LightningFrameInterval;

            if (outlineRenderers != null)
            {
                for (int i = 0; i < outlineRenderers.Length; i++)
                {
                    if (outlineRenderers[i] != null) outlineRenderers[i].enabled = true;
                }
            }

            if (lightningRenderer != null)
            {
                lightningRenderer.enabled = false;
            }

            SyncOutlineRenderers();
        }

        public void DeactivateEnemyBind()
        {
            bindActive = false;
            bindAutoExpireTime = 0f;

            if (outlineRenderers != null)
            {
                for (int i = 0; i < outlineRenderers.Length; i++)
                {
                    if (outlineRenderers[i] != null) outlineRenderers[i].enabled = false;
                }
            }

            if (lightningRenderer != null)
            {
                lightningRenderer.enabled = false;
            }
        }

        private void OnDisable()
        {
            if (mode == VfxMode.EnemyBind)
            {
                DeactivateEnemyBind();
            }
        }

        private void EnsureBindVisuals()
        {
            if (bindInitialized) return;
            bindInitialized = true;

            Transform parentForOutline = targetSpriteRenderer != null ? targetSpriteRenderer.transform : transform;
            Material outlineMat = GetOrCreateOutlineMaterial();

            outlineRenderers = new SpriteRenderer[OutlineCount];
            outlineTransforms = new Transform[OutlineCount];

            for (int i = 0; i < OutlineCount; i++)
            {
                GameObject oObj = new GameObject("DarkKivaCrimsonOutline");
                Transform ot = oObj.transform;
                ot.SetParent(parentForOutline, false);
                ot.localScale = Vector3.one;
                ot.localRotation = Quaternion.identity;

                SpriteRenderer sr = oObj.AddComponent<SpriteRenderer>();
                if (outlineMat != null) sr.sharedMaterial = outlineMat;
                sr.color = CrimsonOutlineColor;
                sr.enabled = false;

                outlineTransforms[i] = ot;
                outlineRenderers[i] = sr;
            }

            Sprite[] frames = GetOrCreateContourLightningFrames();
            GameObject lObj = new GameObject("DarkKivaContourLightning");
            lightningTransform = lObj.transform;
            lightningTransform.SetParent(transform, false);
            lightningTransform.localPosition = Vector3.zero;
            lightningTransform.localRotation = Quaternion.identity;
            lightningTransform.localScale = Vector3.one;

            lightningRenderer = lObj.AddComponent<SpriteRenderer>();
            lightningRenderer.sprite = frames[0];
            lightningRenderer.color = Color.white;
            lightningRenderer.enabled = false;
        }

        private void Update()
        {
            if (mode == VfxMode.ExpandingRing)
            {
                TickExpandingRing();
            }
            else if (mode == VfxMode.EnemyBind && bindActive)
            {
                if (bindAutoExpireTime > 0f && Time.time >= bindAutoExpireTime)
                {
                    DeactivateEnemyBind();
                    return;
                }
            }
        }

        private void LateUpdate()
        {
            if (mode == VfxMode.EnemyBind && bindActive)
            {
                SyncOutlineRenderers();
            }
        }

        private void TickExpandingRing()
        {
            ringElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(ringElapsed / RingDuration);

            // Smooth ease-out expansion across the entire map
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float scale = Mathf.Lerp(RingStartScale, RingEndScale, eased);

            if (ringTransform != null)
            {
                ringTransform.localScale = new Vector3(scale, scale, 1f);
                ringTransform.Rotate(0f, 0f, RingRotationSpeed * Time.deltaTime);
            }

            if (ringRenderer != null)
            {
                // Hold full crimson intensity early, then fade smoothly as it reaches full map radius
                float alpha = t < 0.35f ? 1f : Mathf.Clamp01(1f - (t - 0.35f) / 0.65f);
                alpha = alpha * alpha;
                ringRenderer.color = new Color(1f, 1f, 1f, alpha);
            }

            if (flashRenderer != null && flashTransform != null)
            {
                float ft = Mathf.Clamp01(ringElapsed / FlashDuration);
                if (ft >= 1f)
                {
                    flashRenderer.enabled = false;
                }
                else
                {
                    float flashScale = Mathf.Lerp(1.2f, 11.5f, 1f - (1f - ft) * (1f - ft));
                    flashTransform.localScale = new Vector3(flashScale, flashScale, 1f);
                    float fa = FlashColor.a * (1f - ft) * (1f - ft);
                    flashRenderer.color = new Color(FlashColor.r, FlashColor.g, FlashColor.b, fa);
                }
            }

            if (ringElapsed >= RingDuration)
            {
                Destroy(gameObject);
            }
        }

        private void TickContourLightning()
        {
            if (lightningRenderer == null) return;

            float now = Time.time;
            if (now >= lightningNextFrameTime)
            {
                lightningNextFrameTime = now + LightningFrameInterval;
                lightningFrameIndex++;
                if (lightningFrameIndex >= LightningFrameCount)
                {
                    lightningFrameIndex = 0;
                    lightningCycleCount++;
                    lightningRenderer.flipX = (lightningCycleCount & 1) != 0;
                }

                Sprite[] frames = GetOrCreateContourLightningFrames();
                lightningRenderer.sprite = frames[lightningFrameIndex];
            }

            float flicker = 0.84f + 0.16f * Mathf.Sin(now * 28f + lightningFrameIndex * 1.7f);
            lightningRenderer.color = new Color(1f, 1f, 1f, flicker);
        }

        private void SyncOutlineRenderers()
        {
            if (targetSpriteRenderer == null || outlineRenderers == null) return;

            bool visible = targetSpriteRenderer.enabled && targetSpriteRenderer.gameObject.activeInHierarchy;
            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 14f);
            Color outlineColor = new Color(CrimsonOutlineColor.r, CrimsonOutlineColor.g, CrimsonOutlineColor.b, pulse);

            Vector3 lossy = targetSpriteRenderer.transform.lossyScale;
            float invScaleX = 1f / Mathf.Max(0.25f, Mathf.Abs(lossy.x));
            float invScaleY = 1f / Mathf.Max(0.25f, Mathf.Abs(lossy.y));
            float offX = OutlineOffset * invScaleX;
            float offY = OutlineOffset * invScaleY;

            Sprite currentSprite = targetSpriteRenderer.sprite;
            bool flipX = targetSpriteRenderer.flipX;
            bool flipY = targetSpriteRenderer.flipY;
            int layerId = targetSpriteRenderer.sortingLayerID;
            int order = targetSpriteRenderer.sortingOrder - 1;

            for (int i = 0; i < OutlineCount; i++)
            {
                SpriteRenderer sr = outlineRenderers[i];
                if (sr == null) continue;

                sr.enabled = visible;
                if (!visible) continue;

                sr.sprite = currentSprite;
                sr.flipX = flipX;
                sr.flipY = flipY;
                sr.sortingLayerID = layerId;
                sr.sortingOrder = order;
                sr.color = outlineColor;

                Vector2 dir = OutlineDirections[i];
                outlineTransforms[i].localPosition = new Vector3(dir.x * offX, dir.y * offY, 0f);
            }
        }

        private void SyncLightningRenderer()
        {
            if (lightningRenderer == null || lightningTransform == null) return;

            Bounds bodyBounds;
            int layerId = 0;
            int sortOrder = 10;

            if (targetSpriteRenderer != null)
            {
                bool visible = targetSpriteRenderer.enabled && targetSpriteRenderer.gameObject.activeInHierarchy;
                lightningRenderer.enabled = visible;
                if (!visible) return;

                bodyBounds = targetSpriteRenderer.bounds;
                layerId = targetSpriteRenderer.sortingLayerID;
                sortOrder = targetSpriteRenderer.sortingOrder + 2;
            }
            else
            {
                lightningRenderer.enabled = true;
                bodyBounds = new Bounds(transform.position + Vector3.up * 0.8f, new Vector3(0.9f, 1.6f, 0.1f));
            }

            lightningRenderer.sortingLayerID = layerId;
            lightningRenderer.sortingOrder = sortOrder;

            // Fit the contour-hugging lightning ellipse tightly around the enemy's silhouette bounds
            float targetW = Mathf.Clamp(bodyBounds.size.x * 1.05f, 0.65f, 3.4f);
            float targetH = Mathf.Clamp(bodyBounds.size.y * 1.04f, 0.90f, 3.8f);

            Vector3 parentScale = transform.lossyScale;
            float invParentX = 1f / Mathf.Max(0.05f, Mathf.Abs(parentScale.x));
            float invParentY = 1f / Mathf.Max(0.05f, Mathf.Abs(parentScale.y));

            float scaleX = (targetW / ContourWorldSpanX) * invParentX;
            float scaleY = (targetH / ContourWorldSpanY) * invParentY;

            lightningTransform.position = new Vector3(bodyBounds.center.x, bodyBounds.center.y, bodyBounds.center.z);
            lightningTransform.rotation = Quaternion.identity;
            lightningTransform.localScale = new Vector3(scaleX, scaleY, 1f);
        }

        private static Sprite[] GetOrCreateContourLightningFrames()
        {
            if (cachedContourLightningFrames != null && cachedContourLightningFrames.Length == LightningFrameCount)
            {
                return cachedContourLightningFrames;
            }

            cachedContourLightningFrames = new Sprite[LightningFrameCount];
            for (int i = 0; i < LightningFrameCount; i++)
            {
                cachedContourLightningFrames[i] = GenerateContourLightningFrame(i);
            }
            return cachedContourLightningFrames;
        }

        /// <summary>
        /// Procedurally builds one 128x128 contour-hugging thin crimson lightning frame:
        /// delicate jagged arcs curving tightly along the outer silhouette with a glowing
        /// scarlet-white core, soft red rim, and a completely clear interior.
        /// </summary>
        private static Sprite GenerateContourLightningFrame(int frameIndex)
        {
            const int size = LightningTexSize;
            float[] coreBuf = new float[size * size];
            float[] midBuf = new float[size * size];
            float[] glowBuf = new float[size * size];

            System.Random rng = new System.Random(7331 + frameIndex * 1009);

            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;
            float rx = size * ContourRadiusX;
            float ry = size * ContourRadiusY;

            const int arcCount = 4;
            const int segCount = 9;
            Vector2[] pts = new Vector2[segCount + 1];

            float frameAngleOffset = frameIndex * 0.52f;

            for (int a = 0; a < arcCount; a++)
            {
                float baseAngle = a * (Mathf.PI * 2f / arcCount) + frameAngleOffset + NextRange(rng, -0.22f, 0.22f);
                float span = NextRange(rng, 0.85f, 1.24f);
                float radialBias = NextRange(rng, -1.8f, 2.2f);
                int zigSign = ((a + frameIndex) & 1) == 0 ? 1 : -1;

                for (int p = 0; p <= segCount; p++)
                {
                    float frac = p / (float)segCount;
                    float ang = baseAngle + span * frac;

                    float jitter = 0f;
                    if (p > 0 && p < segCount)
                    {
                        zigSign = -zigSign;
                        jitter = zigSign * NextRange(rng, 1.6f, 4.2f);
                    }

                    float rX = rx + radialBias + jitter;
                    float rY = ry + radialBias + jitter * 1.05f;
                    pts[p] = new Vector2(cx + Mathf.Cos(ang) * rX, cy + Mathf.Sin(ang) * rY);
                }

                for (int p = 0; p < segCount; p++)
                {
                    float midFrac = (p + 0.5f) / segCount;
                    float taper = Mathf.Pow(Mathf.Sin(Mathf.PI * midFrac), 0.55f);
                    RasterizeLightningSegment(
                        coreBuf, midBuf, glowBuf, size,
                        pts[p], pts[p + 1],
                        1.05f, 2.25f, 4.6f,
                        taper);
                }

                // Add a delicate micro-spark branching slightly outward on alternating arcs
                if (((a + frameIndex) & 1) == 0)
                {
                    int branchIdx = 2 + (rng.Next(0, segCount - 4));
                    Vector2 origin = pts[branchIdx];
                    Vector2 outward = (origin - new Vector2(cx, cy)).normalized;
                    Vector2 tangent = new Vector2(-outward.y, outward.x);

                    float dirSign = rng.NextDouble() > 0.5 ? 1f : -1f;
                    Vector2 midPt = origin + outward * NextRange(rng, 2.8f, 4.8f) + tangent * (dirSign * NextRange(rng, 1.5f, 3.2f));
                    Vector2 tipPt = midPt + outward * NextRange(rng, 2.2f, 4.0f) - tangent * (dirSign * NextRange(rng, 0.8f, 2.4f));

                    RasterizeLightningSegment(coreBuf, midBuf, glowBuf, size, origin, midPt, 0.80f, 1.80f, 3.6f, 0.72f);
                    RasterizeLightningSegment(coreBuf, midBuf, glowBuf, size, midPt, tipPt, 0.65f, 1.45f, 2.9f, 0.42f);
                }
            }

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float c = coreBuf[i];
                float m = midBuf[i];
                float g = glowBuf[i];

                float alpha = Mathf.Clamp01(g * 0.58f + m * 0.86f + c * 0.96f);
                if (alpha < 0.012f)
                {
                    pixels[i] = Color.clear;
                    continue;
                }

                float c2 = c * c;
                float r = 1.0f;
                float gr = Mathf.Clamp01(0.06f + m * 0.16f + c2 * 0.78f);
                float bl = Mathf.Clamp01(0.10f + m * 0.12f + c2 * 0.74f);
                pixels[i] = new Color(r, gr, bl, alpha);
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                LightningPixelsPerUnit);
        }

        private static void RasterizeLightningSegment(
            float[] coreBuf,
            float[] midBuf,
            float[] glowBuf,
            int size,
            Vector2 a,
            Vector2 b,
            float coreRadius,
            float midRadius,
            float glowRadius,
            float intensity)
        {
            int pad = Mathf.CeilToInt(glowRadius * 2.2f);
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x)) - pad);
            int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x)) + pad);
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y)) - pad);
            int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y)) + pad);

            Vector2 ab = b - a;
            float abLenSq = ab.sqrMagnitude;
            if (abLenSq < 1e-5f) return;

            float invCoreSq = 1f / (coreRadius * coreRadius);
            float invMidSq = 1f / (midRadius * midRadius);
            float invGlowSq = 1f / (glowRadius * glowRadius);

            for (int y = minY; y <= maxY; y++)
            {
                int row = y * size;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x - a.x;
                    float py = y - a.y;
                    float t = Mathf.Clamp01((px * ab.x + py * ab.y) / abLenSq);
                    float dx = px - ab.x * t;
                    float dy = py - ab.y * t;
                    float distSq = dx * dx + dy * dy;

                    int idx = row + x;

                    float gVal = Mathf.Exp(-distSq * invGlowSq) * 0.48f * intensity;
                    if (gVal > glowBuf[idx]) glowBuf[idx] = gVal;

                    float mVal = Mathf.Exp(-distSq * invMidSq) * intensity;
                    if (mVal > midBuf[idx]) midBuf[idx] = mVal;

                    float cVal = Mathf.Exp(-distSq * invCoreSq) * intensity;
                    if (cVal > coreBuf[idx]) coreBuf[idx] = cVal;
                }
            }
        }

        private static float NextRange(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private static Sprite GetOrLoadRingSprite()
        {
            if (cachedRingSprite != null) return cachedRingSprite;

            cachedRingSprite = Resources.Load<Sprite>(RingResourcePath);
            if (cachedRingSprite != null) return cachedRingSprite;

            // Procedural crimson ring fallback if asset is unavailable in isolated unit tests
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float band = Mathf.Exp(-Mathf.Pow((d - 0.68f) / 0.16f, 2f));
                    float a = d < 0.96f ? Mathf.Clamp01(band) : 0f;
                    pixels[y * size + x] = new Color(1f, 0.12f + 0.5f * band * band, 0.16f + 0.4f * band * band, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            cachedRingSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedRingSprite;
        }

        private static Sprite GetOrCreateFlashSprite()
        {
            if (cachedFlashSprite != null) return cachedFlashSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxR = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            cachedFlashSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
            return cachedFlashSprite;
        }

        private static Material GetOrCreateOutlineMaterial()
        {
            if (cachedOutlineMaterial != null) return cachedOutlineMaterial;

            Shader shader = Shader.Find("GUI/Text Shader");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                cachedOutlineMaterial = new Material(shader);
            }
            return cachedOutlineMaterial;
        }
    }
}
