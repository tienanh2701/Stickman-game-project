using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StickmanGame.VFX
{
    /// <summary>
    /// Object-pooled, zero-GC 2D VFX manager for Eren's Attack Titan form
    /// and Colossal Titan Rumbling stomps.
    /// Uses unified Resources anime sprites (FX_TitanGroundImpact, FX_ColossalTitanLeg) with procedural fallbacks.
    /// </summary>
    public class TitanCombatVfx : MonoBehaviour
    {
        private const int PoolSize = 256;

        private const string GroundImpactResourcePath = "Combat/FX_TitanGroundImpact";
        private const string ColossalLegResourcePath = "Combat/FX_ColossalTitanLeg";

        private const int SortingOrderHorizonFar = -28;
        private const int SortingOrderHorizonSteamFar = -22;
        private const int SortingOrderHorizonMid = -18;
        private const int SortingOrderHorizonSteamNear = -14;
        private const int SortingOrderSteamBehind = 4;
        private const int SortingOrderDust = 8;
        private const int SortingOrderImpact = 10;
        private const int SortingOrderLightning = 12;

        // Palette constants
        private static readonly Color LightningCoreColor = new Color(1.00f, 0.98f, 0.82f, 1.00f);
        private static readonly Color LightningGlowColor = new Color(1.00f, 0.78f, 0.22f, 0.88f);
        private static readonly Color AmberShockColor = new Color(1.00f, 0.68f, 0.18f, 0.92f);
        private static readonly Color CrimsonShockColor = new Color(0.92f, 0.24f, 0.16f, 0.86f);
        private static readonly Color TitanSteamColor = new Color(0.95f, 0.96f, 0.98f, 0.62f);
        private static readonly Color ScorchedSteamColor = new Color(0.94f, 0.88f, 0.80f, 0.74f);
        private static readonly Color RumblingSteamWarmColor = new Color(0.94f, 0.42f, 0.18f, 0.44f);
        private static readonly Color RumblingSteamCrimsonColor = new Color(0.76f, 0.22f, 0.14f, 0.40f);
        private static readonly Color HorizonFarTint = new Color(0.24f, 0.11f, 0.10f, 0.58f);
        private static readonly Color HorizonMidTint = new Color(0.32f, 0.15f, 0.13f, 0.78f);
        private static readonly Color GroundDustColor = new Color(0.76f, 0.70f, 0.62f, 0.78f);
        private static readonly Color RockDebrisColor = new Color(0.38f, 0.34f, 0.31f, 0.96f);

        private enum SpriteKind
        {
            SoftPuff = 0,
            ShockwaveRing = 1,
            LightningBolt = 2,
            RockDebris = 3,
            SlashArc = 4,
            GroundImpact = 5
        }

        private struct VfxSlot
        {
            public GameObject gameObject;
            public Transform transform;
            public SpriteRenderer renderer;
            public bool active;
            public float elapsed;
            public float duration;
            public Vector3 velocity;
            public float drag;
            public float gravity;
            public float angularVelocity;
            public Vector3 startScale;
            public Vector3 endScale;
            public Color baseColor;
            public float fadeInFraction;
            public float fadeOutPower;
            public bool flicker;
        }

        private static TitanCombatVfx instance;
        private static bool isQuitting;

        private static Sprite softPuffSprite;
        private static Sprite shockwaveRingSprite;
        private static Sprite lightningBoltSprite;
        private static Sprite rockDebrisSprite;
        private static Sprite slashArcSprite;
        private static Sprite colossalShinSprite;
        private static Sprite groundImpactSprite;
        private static bool groundImpactLoadAttempted;
        private static Sprite colossalLegSprite;
        private static bool colossalLegLoadAttempted;

        private static readonly List<Texture2D> runtimeTextures = new List<Texture2D>();
        private static readonly List<Sprite> runtimeSprites = new List<Sprite>();

        private VfxSlot[] pool;
        private int nextPoolIndex;
        private bool poolInitialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            isQuitting = false;
            softPuffSprite = null;
            shockwaveRingSprite = null;
            lightningBoltSprite = null;
            rockDebrisSprite = null;
            slashArcSprite = null;
            colossalShinSprite = null;
            groundImpactSprite = null;
            groundImpactLoadAttempted = false;
            colossalLegSprite = null;
            colossalLegLoadAttempted = false;
            runtimeTextures.Clear();
            runtimeSprites.Clear();
        }

        /// <summary>
        /// Ensures a persistent runtime TitanCombatVfx singleton exists in Play Mode.
        /// </summary>
        public static TitanCombatVfx EnsureInstance()
        {
            if (!Application.isPlaying || isQuitting)
            {
                return null;
            }

            if (instance != null)
            {
                instance.EnsureInitialized();
                return instance;
            }

            instance = FindAnyObjectByType<TitanCombatVfx>();
            if (instance != null)
            {
                instance.EnsureInitialized();
                return instance;
            }

            GameObject go = new GameObject("TitanCombatVfx");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TitanCombatVfx>();
            instance.EnsureInitialized();
            return instance;
        }

        /// <summary>
        /// Returns the unified cel-shaded anime ground explosion sprite loaded from Resources/Combat/FX_TitanGroundImpact
        /// with a procedural shockwave ring fallback.
        /// </summary>
        public static Sprite GetTitanGroundImpactSprite()
        {
            if (groundImpactSprite == null && !groundImpactLoadAttempted)
            {
                groundImpactLoadAttempted = true;
                groundImpactSprite = Resources.Load<Sprite>(GroundImpactResourcePath);
            }

            if (groundImpactSprite != null)
            {
                return groundImpactSprite;
            }

            EnsureProceduralSprites();
            return shockwaveRingSprite;
        }

        /// <summary>
        /// Returns the unified tall Colossal Titan leg sprite loaded from Resources/Combat/FX_ColossalTitanLeg
        /// with a procedural fallback. Pivot is bottom-center (0.5, 0.0).
        /// </summary>
        public static Sprite GetColossalLegSprite()
        {
            if (colossalLegSprite == null && !colossalLegLoadAttempted)
            {
                colossalLegLoadAttempted = true;
                colossalLegSprite = Resources.Load<Sprite>(ColossalLegResourcePath);
            }

            if (colossalLegSprite != null)
            {
                return colossalLegSprite;
            }

            return GetColossalShinSprite();
        }

        /// <summary>
        /// Returns a cached procedural towering Colossal Titan shin/upper-leg sprite
        /// matching FX_TitanFoot's dark charcoal anatomical style. Pivot is bottom-center (0.5, 0.0).
        /// </summary>
        public static Sprite GetColossalShinSprite()
        {
            if (colossalShinSprite == null)
            {
                colossalShinSprite = CreateColossalShinSprite();
            }
            return colossalShinSprite;
        }

        /// <summary>
        /// Titan Transform: golden lightning strike column from the sky, expanding amber shockwave ring,
        /// dense white-gray Titan steam burst, and ground rock debris.
        /// </summary>
        public static void SpawnTransformBurst(Vector3 feetPosition)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnTransformBurstInternal(feetPosition);
        }

        /// <summary>
        /// Persistent subtle rising white Titan steam wisps around Eren while transformed.
        /// </summary>
        public static void SpawnTitanSteamWisp(Vector3 bodyCenter, float bodyHalfWidth, float bodyHeight)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnTitanSteamWispInternal(bodyCenter, bodyHalfWidth, bodyHeight);
        }

        /// <summary>
        /// Heavy amber/crimson shockwave rings, ground dust plumes, and flying rock debris
        /// for Titan Ground Slam (Skill U).
        /// </summary>
        public static void SpawnGroundSlamImpact(Vector3 groundCenter, int facingDirection)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnGroundSlamImpactInternal(groundCenter, facingDirection);
        }

        /// <summary>
        /// Heavy amber/crimson swing arc and pressure dust for Titan melee basic attacks (J).
        /// </summary>
        public static void SpawnTitanMeleeSwing(Vector3 swingOrigin, int facingDirection, bool isHeavy = false)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnTitanMeleeSwingInternal(swingOrigin, facingDirection, isHeavy);
        }

        /// <summary>
        /// 360-degree Titan Spin Slash (Dash + J): crimson-amber slash arcs, shockwave ring,
        /// ground dust, and flying rock chips.
        /// </summary>
        public static void SpawnTitanSpinSlash(Vector3 bodyCenter, int facingDirection)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnTitanSpinSlashInternal(bodyCenter, facingDirection);
        }

        /// <summary>
        /// Ground dust kick-up, rock chips, and steam puff when Titan hurls a boulder (Skill I).
        /// </summary>
        public static void SpawnBoulderThrowKickup(Vector3 feetPosition, int facingDirection)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnBoulderThrowKickupInternal(feetPosition, facingDirection);
        }

        /// <summary>
        /// Colossal Titan Rumbling foot landing: unified anime ground explosion, heavy dust cloud,
        /// expanding shockwave ring, scorched steam burst, and flying rock debris.
        /// </summary>
        public static void SpawnColossalStompImpact(Vector3 groundPosition, float scaleFactor = 1f)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnColossalStompImpactInternal(groundPosition, Mathf.Clamp(scaleFactor, 0.7f, 1.5f));
        }

        /// <summary>
        /// Synchronized anime ground explosion burst for Titan thrown boulder impact (Skill I).
        /// </summary>
        public static void SpawnBoulderImpact(Vector3 groundPos, float radius = 7.0f)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.SpawnBoulderImpactInternal(groundPos, Mathf.Max(2.5f, radius));
        }

        /// <summary>
        /// Spawns 2 atmospheric depth layers of distant marching Colossal Titan leg silhouettes
        /// (24-32 densely packed striding legs across the horizon) inside billowing orange-red Rumbling steam clouds.
        /// </summary>
        public static void SpawnRumblingHorizonArmy(float minX, float maxX, float groundY, float duration)
        {
            TitanCombatVfx mgr = EnsureInstance();
            if (mgr == null) return;
            mgr.StartCoroutine(mgr.RumblingHorizonArmyRoutine(minX, maxX, groundY, Mathf.Max(0.8f, duration)));
        }

        private void Awake()
        {
            if (!Application.isPlaying) return;

            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
            EnsureInitialized();
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }

            if (isQuitting)
            {
                for (int i = 0; i < runtimeSprites.Count; i++)
                {
                    if (runtimeSprites[i] != null) Destroy(runtimeSprites[i]);
                }
                runtimeSprites.Clear();

                for (int i = 0; i < runtimeTextures.Count; i++)
                {
                    if (runtimeTextures[i] != null) Destroy(runtimeTextures[i]);
                }
                runtimeTextures.Clear();

                softPuffSprite = null;
                shockwaveRingSprite = null;
                lightningBoltSprite = null;
                rockDebrisSprite = null;
                slashArcSprite = null;
                colossalShinSprite = null;
                groundImpactSprite = null;
                groundImpactLoadAttempted = false;
                colossalLegSprite = null;
                colossalLegLoadAttempted = false;
            }
        }

        private void EnsureInitialized()
        {
            if (poolInitialized) return;
            poolInitialized = true;

            EnsureProceduralSprites();
            pool = new VfxSlot[PoolSize];

            for (int i = 0; i < PoolSize; i++)
            {
                GameObject obj = new GameObject($"TitanVfx_{i:000}");
                obj.transform.SetParent(transform, false);

                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = SortingOrderImpact;
                sr.sprite = softPuffSprite;
                obj.SetActive(false);

                pool[i] = new VfxSlot
                {
                    gameObject = obj,
                    transform = obj.transform,
                    renderer = sr,
                    active = false
                };
            }
        }

        #region Spawn Implementations

        private void SpawnGroundImpactCenterpiece(
            Vector3 groundPosition,
            float scale,
            float duration,
            int sortingOrder,
            Color tint,
            bool randomFlipX = true)
        {
            float flip = (randomFlipX && Random.value > 0.5f) ? -1f : 1f;
            float startMul = 0.58f;
            float endMul = 1.12f;

            SpawnSlot(
                SpriteKind.GroundImpact,
                groundPosition,
                Random.Range(-3.5f, 3.5f),
                new Vector3(flip * scale * startMul, scale * (startMul * 0.92f), 1f),
                new Vector3(flip * scale * endMul, scale * (endMul * 1.04f), 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: duration,
                tint,
                sortingOrder,
                fadeInFraction: 0.05f,
                fadeOutPower: 1.55f,
                flicker: false);
        }

        private void SpawnTransformBurstInternal(Vector3 feetPosition)
        {
            EnsureInitialized();

            // 0. Unified cel-shaded anime ground impact burst at Eren's feet
            SpawnGroundImpactCenterpiece(
                feetPosition,
                scale: 1.48f,
                duration: 0.52f,
                sortingOrder: SortingOrderImpact + 2,
                tint: new Color(1.00f, 0.96f, 0.86f, 0.98f));

            // 1. Golden lightning strike column descending from the sky (core + outer aura + secondary fork)
            Vector3 boltBase = new Vector3(feetPosition.x, feetPosition.y + 0.1f, 0f);
            SpawnSlot(
                SpriteKind.LightningBolt,
                boltBase,
                Random.Range(-2.5f, 2.5f),
                new Vector3(4.2f, 6.2f, 1f),
                new Vector3(5.6f, 6.5f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.42f,
                LightningGlowColor,
                SortingOrderLightning,
                fadeInFraction: 0.04f,
                fadeOutPower: 1.85f,
                flicker: true);

            SpawnSlot(
                SpriteKind.LightningBolt,
                boltBase + new Vector3(Random.Range(-0.18f, 0.18f), 0f, 0f),
                Random.Range(-4f, 4f),
                new Vector3(2.2f, 6.4f, 1f),
                new Vector3(1.4f, 6.6f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.36f,
                LightningCoreColor,
                SortingOrderLightning + 1,
                fadeInFraction: 0.03f,
                fadeOutPower: 2.1f,
                flicker: true);

            // Secondary angled fork
            SpawnSlot(
                SpriteKind.LightningBolt,
                boltBase + new Vector3(Random.Range(-0.7f, 0.7f), 0.2f, 0f),
                Random.Range(-14f, 14f),
                new Vector3(1.5f, 4.6f, 1f),
                new Vector3(1.0f, 4.9f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.28f,
                LightningGlowColor,
                SortingOrderLightning,
                fadeInFraction: 0.05f,
                fadeOutPower: 2.0f,
                flicker: true);

            // Bright golden ground impact flash
            SpawnSlot(
                SpriteKind.SoftPuff,
                feetPosition + new Vector3(0f, 0.8f, 0f),
                0f,
                new Vector3(2.8f, 2.2f, 1f),
                new Vector3(5.4f, 3.6f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.30f,
                new Color(1f, 0.90f, 0.45f, 0.85f),
                SortingOrderLightning,
                fadeInFraction: 0.04f,
                fadeOutPower: 2.2f,
                flicker: false);

            // 2. Expanding amber shockwave rings (radial + ground-plane)
            SpawnSlot(
                SpriteKind.ShockwaveRing,
                feetPosition + new Vector3(0f, 0.9f, 0f),
                Random.Range(0f, 360f),
                new Vector3(0.8f, 0.8f, 1f),
                new Vector3(6.8f, 6.8f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 25f,
                duration: 0.40f,
                AmberShockColor,
                SortingOrderImpact + 1,
                fadeInFraction: 0.05f,
                fadeOutPower: 1.65f,
                flicker: false);

            SpawnSlot(
                SpriteKind.ShockwaveRing,
                feetPosition + new Vector3(0f, 0.15f, 0f),
                0f,
                new Vector3(1.4f, 0.45f, 1f),
                new Vector3(8.5f, 2.0f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.44f,
                new Color(1f, 0.78f, 0.28f, 0.88f),
                SortingOrderImpact,
                fadeInFraction: 0.05f,
                fadeOutPower: 1.5f,
                flicker: false);

            // 3. Dense white-gray Titan steam burst billowing outward and upward
            const int steamCount = 14;
            for (int i = 0; i < steamCount; i++)
            {
                float t = i / (float)(steamCount - 1);
                float side = Mathf.Lerp(-1f, 1f, t) + Random.Range(-0.15f, 0.15f);
                Vector3 pos = feetPosition + new Vector3(side * Random.Range(0.4f, 1.5f), Random.Range(0.2f, 2.2f), 0f);
                float startS = Random.Range(1.2f, 2.0f);
                float endS = startS * Random.Range(1.75f, 2.45f);
                Vector3 vel = new Vector3(side * Random.Range(2.2f, 5.2f), Random.Range(1.4f, 3.8f), 0f);

                float shade = Random.Range(0.84f, 0.98f);
                Color steamCol = new Color(shade, shade, Mathf.Min(1f, shade + 0.02f), Random.Range(0.60f, 0.82f));

                SpawnSlot(
                    SpriteKind.SoftPuff,
                    pos,
                    Random.Range(-25f, 25f),
                    new Vector3(startS, startS * 0.92f, 1f),
                    new Vector3(endS, endS * 1.05f, 1f),
                    vel,
                    drag: 2.6f,
                    gravity: -0.4f,
                    angularVelocity: Random.Range(-28f, 28f),
                    duration: Random.Range(0.65f, 1.05f),
                    steamCol,
                    (i % 2 == 0) ? SortingOrderDust : SortingOrderSteamBehind,
                    fadeInFraction: 0.10f,
                    fadeOutPower: 1.35f,
                    flicker: false);
            }

            // 4. Flying rock debris chunks
            SpawnRockDebrisBurst(feetPosition + Vector3.up * 0.15f, 7, 1.15f);
        }

        private void SpawnTitanSteamWispInternal(Vector3 bodyCenter, float bodyHalfWidth, float bodyHeight)
        {
            EnsureInitialized();

            int count = Random.value > 0.6f ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                float rx = Random.Range(-bodyHalfWidth, bodyHalfWidth);
                float ry = Random.Range(-bodyHeight * 0.25f, bodyHeight * 0.55f);
                Vector3 pos = new Vector3(bodyCenter.x + rx, bodyCenter.y + ry, 0f);

                float startS = Random.Range(0.55f, 0.95f);
                float endS = startS * Random.Range(1.8f, 2.5f);
                Vector3 vel = new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(1.25f, 2.25f), 0f);

                Color col = TitanSteamColor;
                col.a = Random.Range(0.32f, 0.52f);

                SpawnSlot(
                    SpriteKind.SoftPuff,
                    pos,
                    Random.Range(-30f, 30f),
                    new Vector3(startS, startS * 0.9f, 1f),
                    new Vector3(endS, endS * 1.1f, 1f),
                    vel,
                    drag: 1.2f,
                    gravity: -0.35f,
                    angularVelocity: Random.Range(-22f, 22f),
                    duration: Random.Range(0.65f, 1.05f),
                    col,
                    SortingOrderSteamBehind,
                    fadeInFraction: 0.22f,
                    fadeOutPower: 1.45f,
                    flicker: false);
            }
        }

        private void SpawnGroundSlamImpactInternal(Vector3 groundCenter, int facingDirection)
        {
            EnsureInitialized();

            // Centerpiece unified anime cel-shaded ground impact burst
            SpawnGroundImpactCenterpiece(
                groundCenter,
                scale: 1.38f,
                duration: 0.48f,
                sortingOrder: SortingOrderImpact + 2,
                tint: Color.white);

            // Primary ground-plane amber shockwave ring
            SpawnSlot(
                SpriteKind.ShockwaveRing,
                groundCenter + new Vector3(0f, 0.12f, 0f),
                0f,
                new Vector3(1.2f, 0.45f, 1f),
                new Vector3(7.4f, 1.85f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.34f,
                AmberShockColor,
                SortingOrderImpact,
                fadeInFraction: 0.05f,
                fadeOutPower: 1.55f,
                flicker: false);

            // Secondary crimson-amber radial burst ring
            SpawnSlot(
                SpriteKind.ShockwaveRing,
                groundCenter + new Vector3(0f, 0.45f, 0f),
                Random.Range(0f, 360f),
                new Vector3(0.7f, 0.7f, 1f),
                new Vector3(4.8f, 4.8f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: -35f,
                duration: 0.28f,
                CrimsonShockColor,
                SortingOrderImpact + 1,
                fadeInFraction: 0.04f,
                fadeOutPower: 1.7f,
                flicker: false);

            // Ground dust plumes erupting left & right
            for (int i = 0; i < 8; i++)
            {
                float dir = (i % 2 == 0) ? 1f : -1f;
                float dist = Random.Range(0.25f, 1.45f);
                Vector3 pos = groundCenter + new Vector3(dir * dist, Random.Range(0.08f, 0.35f), 0f);
                float startS = Random.Range(0.95f, 1.55f);
                float endS = startS * Random.Range(1.65f, 2.25f);
                Vector3 vel = new Vector3(dir * Random.Range(2.6f, 5.8f), Random.Range(0.7f, 2.1f), 0f);

                Color dustCol = Color.Lerp(GroundDustColor, ScorchedSteamColor, Random.Range(0f, 0.45f));
                dustCol.a = Random.Range(0.62f, 0.85f);

                SpawnSlot(
                    SpriteKind.SoftPuff,
                    pos,
                    Random.Range(-25f, 25f),
                    new Vector3(startS, startS * 0.82f, 1f),
                    new Vector3(endS, endS * 0.96f, 1f),
                    vel,
                    drag: 3.4f,
                    gravity: 0f,
                    angularVelocity: Random.Range(-30f, 30f),
                    duration: Random.Range(0.42f, 0.68f),
                    dustCol,
                    SortingOrderDust,
                    fadeInFraction: 0.08f,
                    fadeOutPower: 1.45f,
                    flicker: false);
            }

            // Flying rock debris chunks
            SpawnRockDebrisBurst(groundCenter + new Vector3(facingDirection * 0.2f, 0.15f, 0f), 9, 1.15f);
        }

        private void SpawnTitanMeleeSwingInternal(Vector3 swingOrigin, int facingDirection, bool isHeavy)
        {
            EnsureInitialized();

            float dir = facingDirection >= 0 ? 1f : -1f;
            float scaleMul = isHeavy ? 1.35f : 1.05f;

            // Crimson-amber heavy slash arc
            SpawnSlot(
                SpriteKind.SlashArc,
                swingOrigin,
                Random.Range(-14f, 14f),
                new Vector3(dir * 1.6f * scaleMul, 1.25f * scaleMul, 1f),
                new Vector3(dir * 2.75f * scaleMul, 1.55f * scaleMul, 1f),
                new Vector3(dir * 3.8f, 0.25f, 0f),
                drag: 5.0f,
                gravity: 0f,
                angularVelocity: -dir * 45f,
                duration: 0.20f,
                Color.Lerp(AmberShockColor, CrimsonShockColor, 0.45f),
                SortingOrderImpact + 1,
                fadeInFraction: 0.06f,
                fadeOutPower: 1.85f,
                flicker: false);

            // Inner bright amber accent
            SpawnSlot(
                SpriteKind.SlashArc,
                swingOrigin + new Vector3(dir * 0.15f, 0f, 0f),
                Random.Range(-10f, 10f),
                new Vector3(dir * 1.2f * scaleMul, 0.85f * scaleMul, 1f),
                new Vector3(dir * 2.2f * scaleMul, 0.95f * scaleMul, 1f),
                new Vector3(dir * 4.4f, 0.15f, 0f),
                drag: 5.2f,
                gravity: 0f,
                angularVelocity: -dir * 35f,
                duration: 0.16f,
                new Color(1f, 0.90f, 0.55f, 0.88f),
                SortingOrderImpact + 2,
                fadeInFraction: 0.05f,
                fadeOutPower: 2.0f,
                flicker: false);

            // Pressure dust / steam puffs
            for (int i = 0; i < 3; i++)
            {
                Vector3 puffPos = swingOrigin + new Vector3(dir * Random.Range(0.2f, 0.9f), Random.Range(-0.45f, 0.45f), 0f);
                float s = Random.Range(0.55f, 0.90f) * scaleMul;
                SpawnSlot(
                    SpriteKind.SoftPuff,
                    puffPos,
                    Random.Range(-20f, 20f),
                    new Vector3(s, s * 0.85f, 1f),
                    new Vector3(s * 1.75f, s * 1.45f, 1f),
                    new Vector3(dir * Random.Range(2.4f, 4.2f), Random.Range(-0.3f, 0.8f), 0f),
                    drag: 4.5f,
                    gravity: 0f,
                    angularVelocity: Random.Range(-25f, 25f),
                    duration: Random.Range(0.24f, 0.34f),
                    new Color(0.95f, 0.86f, 0.74f, 0.55f),
                    SortingOrderDust,
                    fadeInFraction: 0.08f,
                    fadeOutPower: 1.5f,
                    flicker: false);
            }
        }

        private void SpawnTitanSpinSlashInternal(Vector3 bodyCenter, int facingDirection)
        {
            EnsureInitialized();

            float dir = facingDirection >= 0 ? 1f : -1f;

            // Expanding crimson-amber shockwave ring around the spin
            SpawnSlot(
                SpriteKind.ShockwaveRing,
                bodyCenter,
                Random.Range(0f, 360f),
                new Vector3(1.1f, 0.85f, 1f),
                new Vector3(4.8f, 3.6f, 1f),
                new Vector3(dir * 2.0f, 0f, 0f),
                drag: 3.5f,
                gravity: 0f,
                angularVelocity: -dir * 180f,
                duration: 0.26f,
                CrimsonShockColor,
                SortingOrderImpact,
                fadeInFraction: 0.05f,
                fadeOutPower: 1.65f,
                flicker: false);

            // Opposing crescent slash arcs for 360-degree sweep
            for (int i = 0; i < 2; i++)
            {
                float side = (i == 0) ? dir : -dir;
                float rot = (i == 0) ? 10f : 190f;
                SpawnSlot(
                    SpriteKind.SlashArc,
                    bodyCenter + new Vector3(side * 0.85f, Random.Range(-0.25f, 0.35f), 0f),
                    rot,
                    new Vector3(side * 2.2f, 1.35f, 1f),
                    new Vector3(side * 3.4f, 1.65f, 1f),
                    new Vector3(side * 3.2f, 0.1f, 0f),
                    drag: 4.2f,
                    gravity: 0f,
                    angularVelocity: -dir * 160f,
                    duration: 0.24f,
                    (i == 0) ? AmberShockColor : CrimsonShockColor,
                    SortingOrderImpact + 1,
                    fadeInFraction: 0.05f,
                    fadeOutPower: 1.75f,
                    flicker: false);
            }

            // Swirling ground dust + rock chips
            Vector3 feetPos = new Vector3(bodyCenter.x, bodyCenter.y - 1.0f, 0f);
            for (int i = 0; i < 5; i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                float s = Random.Range(0.75f, 1.25f);
                SpawnSlot(
                    SpriteKind.SoftPuff,
                    feetPos + new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(0.05f, 0.35f), 0f),
                    Random.Range(-25f, 25f),
                    new Vector3(s, s * 0.8f, 1f),
                    new Vector3(s * 1.9f, s * 1.4f, 1f),
                    new Vector3(side * Random.Range(2.0f, 4.4f), Random.Range(0.4f, 1.5f), 0f),
                    drag: 3.8f,
                    gravity: 0f,
                    angularVelocity: Random.Range(-40f, 40f),
                    duration: Random.Range(0.32f, 0.48f),
                    GroundDustColor,
                    SortingOrderDust,
                    fadeInFraction: 0.08f,
                    fadeOutPower: 1.45f,
                    flicker: false);
            }

            SpawnRockDebrisBurst(feetPos, 4, 0.85f);
        }

        private void SpawnBoulderThrowKickupInternal(Vector3 feetPosition, int facingDirection)
        {
            EnsureInitialized();

            float dir = facingDirection >= 0 ? 1f : -1f;

            // Ground dust kick-up under and behind planting feet
            for (int i = 0; i < 6; i++)
            {
                float backDist = Random.Range(-0.4f, 1.3f);
                Vector3 pos = feetPosition + new Vector3(-dir * backDist, Random.Range(0.05f, 0.32f), 0f);
                float s = Random.Range(0.75f, 1.35f);
                Vector3 vel = new Vector3(-dir * Random.Range(1.8f, 4.6f), Random.Range(0.45f, 1.65f), 0f);

                SpawnSlot(
                    SpriteKind.SoftPuff,
                    pos,
                    Random.Range(-20f, 20f),
                    new Vector3(s, s * 0.85f, 1f),
                    new Vector3(s * 1.9f, s * 1.5f, 1f),
                    vel,
                    drag: 3.4f,
                    gravity: 0f,
                    angularVelocity: Random.Range(-25f, 25f),
                    duration: Random.Range(0.36f, 0.56f),
                    GroundDustColor,
                    SortingOrderDust,
                    fadeInFraction: 0.08f,
                    fadeOutPower: 1.45f,
                    flicker: false);
            }

            // Forward exertion shockwave ring at release
            SpawnSlot(
                SpriteKind.ShockwaveRing,
                feetPosition + new Vector3(dir * 1.1f, 1.2f, 0f),
                0f,
                new Vector3(0.45f, 0.9f, 1f),
                new Vector3(1.6f, 2.8f, 1f),
                new Vector3(dir * 2.2f, 0f, 0f),
                drag: 4.5f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.22f,
                new Color(1f, 0.82f, 0.45f, 0.72f),
                SortingOrderImpact,
                fadeInFraction: 0.05f,
                fadeOutPower: 1.8f,
                flicker: false);

            SpawnRockDebrisBurst(feetPosition + new Vector3(dir * 0.4f, 0.15f, 0f), 5, 0.90f);
        }

        private void SpawnColossalStompImpactInternal(Vector3 groundPosition, float scaleFactor)
        {
            EnsureInitialized();

            // 0. Centerpiece unified anime cel-shaded ground impact burst
            SpawnGroundImpactCenterpiece(
                groundPosition,
                scale: 1.28f * scaleFactor,
                duration: 0.46f,
                sortingOrder: SortingOrderImpact + 2,
                tint: Color.white);

            // 1. Wide expanding ground shockwave ring (amber-crimson scorch)
            SpawnSlot(
                SpriteKind.ShockwaveRing,
                groundPosition + new Vector3(0f, 0.15f, 0f),
                0f,
                new Vector3(1.6f * scaleFactor, 0.5f * scaleFactor, 1f),
                new Vector3(8.8f * scaleFactor, 2.2f * scaleFactor, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.42f,
                AmberShockColor,
                SortingOrderImpact,
                fadeInFraction: 0.04f,
                fadeOutPower: 1.55f,
                flicker: false);

            SpawnSlot(
                SpriteKind.ShockwaveRing,
                groundPosition + new Vector3(0f, 0.22f, 0f),
                0f,
                new Vector3(1.1f * scaleFactor, 0.35f * scaleFactor, 1f),
                new Vector3(6.2f * scaleFactor, 1.55f * scaleFactor, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.32f,
                CrimsonShockColor,
                SortingOrderImpact + 1,
                fadeInFraction: 0.04f,
                fadeOutPower: 1.75f,
                flicker: false);

            // 2. Heavy ground-impact dust clouds erupting sideways
            for (int i = 0; i < 8; i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                float spread = Random.Range(0.4f, 2.2f) * scaleFactor;
                Vector3 pos = groundPosition + new Vector3(side * spread, Random.Range(0.05f, 0.45f), 0f);
                float startS = Random.Range(1.25f, 1.95f) * scaleFactor;
                float endS = startS * Random.Range(1.75f, 2.35f);
                Vector3 vel = new Vector3(side * Random.Range(3.2f, 6.8f) * scaleFactor, Random.Range(0.6f, 2.2f), 0f);

                Color dustCol = GroundDustColor;
                dustCol.a = Random.Range(0.68f, 0.90f);

                SpawnSlot(
                    SpriteKind.SoftPuff,
                    pos,
                    Random.Range(-25f, 25f),
                    new Vector3(startS, startS * 0.78f, 1f),
                    new Vector3(endS, endS * 0.95f, 1f),
                    vel,
                    drag: 3.2f,
                    gravity: 0f,
                    angularVelocity: Random.Range(-28f, 28f),
                    duration: Random.Range(0.48f, 0.76f),
                    dustCol,
                    SortingOrderDust,
                    fadeInFraction: 0.07f,
                    fadeOutPower: 1.4f,
                    flicker: false);
            }

            // 3. Scorched Titan steam burst rising around the colossal ankle
            for (int i = 0; i < 6; i++)
            {
                float rx = Random.Range(-1.8f, 1.8f) * scaleFactor;
                Vector3 pos = groundPosition + new Vector3(rx, Random.Range(0.35f, 1.4f), 0f);
                float startS = Random.Range(1.1f, 1.75f) * scaleFactor;
                float endS = startS * Random.Range(1.9f, 2.6f);
                Vector3 vel = new Vector3(rx * 0.85f + Random.Range(-0.8f, 0.8f), Random.Range(2.4f, 4.6f), 0f);

                Color steamCol = Color.Lerp(TitanSteamColor, ScorchedSteamColor, Random.Range(0.2f, 0.8f));
                steamCol.a = Random.Range(0.55f, 0.78f);

                SpawnSlot(
                    SpriteKind.SoftPuff,
                    pos,
                    Random.Range(-30f, 30f),
                    new Vector3(startS, startS * 0.95f, 1f),
                    new Vector3(endS, endS * 1.15f, 1f),
                    vel,
                    drag: 1.8f,
                    gravity: -0.6f,
                    angularVelocity: Random.Range(-24f, 24f),
                    duration: Random.Range(0.60f, 0.95f),
                    steamCol,
                    SortingOrderImpact,
                    fadeInFraction: 0.12f,
                    fadeOutPower: 1.35f,
                    flicker: false);
            }

            // 4. Flying rock debris
            SpawnRockDebrisBurst(groundPosition + Vector3.up * 0.15f, 7, scaleFactor * 1.2f);
        }

        private void SpawnBoulderImpactInternal(Vector3 groundPos, float radius)
        {
            EnsureInitialized();

            float scaleFactor = Mathf.Clamp(radius / 4.2f, 1.15f, 2.2f);

            // 1. Centerpiece unified anime ground impact explosion
            SpawnGroundImpactCenterpiece(
                groundPos,
                scale: scaleFactor,
                duration: 0.56f,
                sortingOrder: SortingOrderImpact + 3,
                tint: Color.white);

            // 2. Wide expanding ground & radial shockwave rings matching boulder blast radius
            SpawnSlot(
                SpriteKind.ShockwaveRing,
                groundPos + new Vector3(0f, 0.18f, 0f),
                0f,
                new Vector3(1.5f * scaleFactor, 0.52f * scaleFactor, 1f),
                new Vector3(radius * 1.85f, radius * 0.48f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: 0f,
                duration: 0.42f,
                AmberShockColor,
                SortingOrderImpact + 1,
                fadeInFraction: 0.04f,
                fadeOutPower: 1.55f,
                flicker: false);

            SpawnSlot(
                SpriteKind.ShockwaveRing,
                groundPos + new Vector3(0f, 0.55f, 0f),
                Random.Range(0f, 360f),
                new Vector3(1.0f * scaleFactor, 1.0f * scaleFactor, 1f),
                new Vector3(radius * 1.35f, radius * 1.35f, 1f),
                Vector3.zero,
                drag: 0f,
                gravity: 0f,
                angularVelocity: -28f,
                duration: 0.34f,
                CrimsonShockColor,
                SortingOrderImpact + 2,
                fadeInFraction: 0.04f,
                fadeOutPower: 1.75f,
                flicker: false);

            // 3. Heavy ground dust & scorched smoke plumes
            for (int i = 0; i < 10; i++)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                float dist = Random.Range(0.35f, 2.4f) * (scaleFactor * 0.85f);
                Vector3 pos = groundPos + new Vector3(side * dist, Random.Range(0.08f, 0.55f), 0f);
                float startS = Random.Range(1.25f, 2.05f) * (scaleFactor * 0.85f);
                float endS = startS * Random.Range(1.8f, 2.4f);
                Vector3 vel = new Vector3(side * Random.Range(3.2f, 7.2f), Random.Range(0.9f, 2.8f), 0f);

                Color dustCol = Color.Lerp(GroundDustColor, ScorchedSteamColor, Random.Range(0.15f, 0.65f));
                dustCol.a = Random.Range(0.65f, 0.88f);

                SpawnSlot(
                    SpriteKind.SoftPuff,
                    pos,
                    Random.Range(-25f, 25f),
                    new Vector3(startS, startS * 0.82f, 1f),
                    new Vector3(endS, endS * 0.98f, 1f),
                    vel,
                    drag: 3.1f,
                    gravity: 0f,
                    angularVelocity: Random.Range(-30f, 30f),
                    duration: Random.Range(0.46f, 0.76f),
                    dustCol,
                    SortingOrderDust,
                    fadeInFraction: 0.07f,
                    fadeOutPower: 1.45f,
                    flicker: false);
            }

            // 4. Flying boulder rock debris
            SpawnRockDebrisBurst(groundPos + Vector3.up * 0.25f, 11, scaleFactor * 0.95f);
        }

        private struct HorizonLegState
        {
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector3 basePos;
            public Color targetColor;
            public float phaseOffset;
            public float strideSpeed;
            public float strideLift;
            public float baseTilt;
        }

        private IEnumerator RumblingHorizonArmyRoutine(float minX, float maxX, float groundY, float duration)
        {
            EnsureInitialized();

            Sprite legSprite = GetColossalLegSprite();
            if (legSprite == null) yield break;

            GameObject armyRoot = new GameObject("RumblingHorizonArmy");
            armyRoot.transform.SetParent(transform, false);

            // 2 atmospheric depth layers: 52 densely packed distant Colossal Titan legs marching across the horizon
            int farCount = 30;
            int midCount = 22;
            int totalCount = farCount + midCount;
            HorizonLegState[] legs = new HorizonLegState[totalCount];

            float spriteHeight = Mathf.Max(1f, legSprite.bounds.size.y);
            float camTopY = groundY + 11f;
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                camTopY = cam.transform.position.y + cam.orthographicSize;
            }
            float minHorizonHeight = Mathf.Max(9.5f, (camTopY - groundY) + 2.2f);

            float farMinX = minX - 4.0f;
            float farMaxX = maxX + 4.0f;
            float farStep = (farMaxX - farMinX) / Mathf.Max(1, farCount);

            int idx = 0;
            // Layer 1: Far horizon wall of Colossal Titan legs (sortingOrder = -28)
            for (int i = 0; i < farCount; i++)
            {
                float x = farMinX + (i + 0.5f) * farStep + Random.Range(-0.35f, 0.35f) * farStep;
                float y = groundY + Random.Range(0.25f, 0.75f);
                float heightMul = Random.Range(1.05f, 1.28f);
                float scaleY = (minHorizonHeight / spriteHeight) * heightMul;
                float scaleX = scaleY * Random.Range(0.76f, 0.92f) * (Random.value > 0.5f ? 1f : -1f);
                float tilt = Random.Range(-3.5f, 3.5f);

                GameObject go = new GameObject($"HorizonLeg_Far_{i:00}");
                go.transform.SetParent(armyRoot.transform, false);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = legSprite;
                sr.sortingOrder = SortingOrderHorizonFar;
                Color tint = HorizonFarTint;
                tint.r *= Random.Range(0.88f, 1.12f);
                tint.g *= Random.Range(0.88f, 1.10f);
                tint.b *= Random.Range(0.88f, 1.10f);
                sr.color = new Color(tint.r, tint.g, tint.b, 0f);

                legs[idx++] = new HorizonLegState
                {
                    transform = go.transform,
                    renderer = sr,
                    basePos = new Vector3(x, y, 0f),
                    targetColor = tint,
                    phaseOffset = Random.Range(0f, Mathf.PI * 2f),
                    strideSpeed = Random.Range(3.2f, 4.6f),
                    strideLift = Random.Range(1.1f, 2.0f),
                    baseTilt = tilt
                };
            }

            float midMinX = minX - 2.8f;
            float midMaxX = maxX + 2.8f;
            float midStep = (midMaxX - midMinX) / Mathf.Max(1, midCount);

            // Layer 2: Mid-far marching Colossal Titan legs (sortingOrder = -18)
            for (int i = 0; i < midCount; i++)
            {
                float x = midMinX + (i + 0.5f) * midStep + Random.Range(-0.35f, 0.35f) * midStep;
                float y = groundY + Random.Range(0.05f, 0.40f);
                float heightMul = Random.Range(1.18f, 1.46f);
                float scaleY = (minHorizonHeight / spriteHeight) * heightMul;
                float scaleX = scaleY * Random.Range(0.82f, 0.98f) * (Random.value > 0.5f ? 1f : -1f);
                float tilt = Random.Range(-4.0f, 4.0f);

                GameObject go = new GameObject($"HorizonLeg_Mid_{i:00}");
                go.transform.SetParent(armyRoot.transform, false);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = legSprite;
                sr.sortingOrder = SortingOrderHorizonMid;
                Color tint = HorizonMidTint;
                tint.r *= Random.Range(0.90f, 1.12f);
                tint.g *= Random.Range(0.90f, 1.10f);
                tint.b *= Random.Range(0.90f, 1.10f);
                sr.color = new Color(tint.r, tint.g, tint.b, 0f);

                legs[idx++] = new HorizonLegState
                {
                    transform = go.transform,
                    renderer = sr,
                    basePos = new Vector3(x, y, 0f),
                    targetColor = tint,
                    phaseOffset = Random.Range(0f, Mathf.PI * 2f),
                    strideSpeed = Random.Range(3.6f, 5.2f),
                    strideLift = Random.Range(1.6f, 2.8f),
                    baseTilt = tilt
                };
            }

            float fadeInTime = 0.35f;
            float fadeOutTime = 0.65f;
            float totalTime = fadeInTime + duration + fadeOutTime;
            float elapsed = 0f;
            float nextSteamTime = 0f;

            while (elapsed < totalTime)
            {
                elapsed += Time.deltaTime;

                float alphaMul;
                if (elapsed < fadeInTime)
                {
                    alphaMul = Mathf.Clamp01(elapsed / fadeInTime);
                }
                else if (elapsed > fadeInTime + duration)
                {
                    alphaMul = Mathf.Clamp01(1f - (elapsed - fadeInTime - duration) / fadeOutTime);
                }
                else
                {
                    alphaMul = 1f;
                }

                for (int i = 0; i < legs.Length; i++)
                {
                    HorizonLegState st = legs[i];
                    if (st.transform == null || st.renderer == null) continue;

                    // Heavy marching stomp wave: lifts cleanly, plants solidly on the ground
                    float wave = Mathf.Sin(elapsed * st.strideSpeed + st.phaseOffset);
                    float lift = wave > 0f ? Mathf.Pow(wave, 0.75f) * st.strideLift : 0f;
                    float sway = Mathf.Cos(elapsed * st.strideSpeed + st.phaseOffset) * 1.4f;

                    st.transform.position = new Vector3(st.basePos.x, st.basePos.y + lift, 0f);
                    st.transform.localRotation = Quaternion.Euler(0f, 0f, st.baseTilt + sway);

                    Color c = st.targetColor;
                    c.a = st.targetColor.a * alphaMul;
                    st.renderer.color = c;
                }

                // Billowing orange-red Rumbling steam clouds across the horizon
                if (elapsed >= nextSteamTime && elapsed < fadeInTime + duration)
                {
                    nextSteamTime = elapsed + 0.12f;
                    for (int s = 0; s < 3; s++)
                    {
                        float sx = Random.Range(minX - 2.5f, maxX + 2.5f);
                        float sy = groundY + Random.Range(-0.1f, 2.2f);
                        float startS = Random.Range(2.4f, 4.2f);
                        float endS = startS * Random.Range(1.65f, 2.25f);
                        Vector3 vel = new Vector3(Random.Range(-1.1f, 1.1f), Random.Range(1.2f, 2.8f), 0f);
                        Color steamCol = Color.Lerp(RumblingSteamWarmColor, RumblingSteamCrimsonColor, Random.value);
                        steamCol.a *= Random.Range(0.75f, 1.15f);
                        int order = (s % 2 == 0) ? SortingOrderHorizonSteamFar : SortingOrderHorizonSteamNear;

                        SpawnSlot(
                            SpriteKind.SoftPuff,
                            new Vector3(sx, sy, 0f),
                            Random.Range(-30f, 30f),
                            new Vector3(startS, startS * 0.85f, 1f),
                            new Vector3(endS, endS * 1.1f, 1f),
                            vel,
                            drag: 1.0f,
                            gravity: -0.35f,
                            angularVelocity: Random.Range(-18f, 18f),
                            duration: Random.Range(0.95f, 1.55f),
                            steamCol,
                            order,
                            fadeInFraction: 0.22f,
                            fadeOutPower: 1.35f,
                            flicker: false);
                    }
                }

                yield return null;
            }

            if (armyRoot != null)
            {
                Destroy(armyRoot);
            }
        }

        private void SpawnRockDebrisBurst(Vector3 origin, int count, float scaleMul)
        {
            for (int i = 0; i < count; i++)
            {
                float dir = (i % 2 == 0) ? 1f : -1f;
                Vector3 pos = origin + new Vector3(Random.Range(-0.8f, 0.8f) * scaleMul, Random.Range(0f, 0.25f), 0f);
                float s = Random.Range(0.45f, 0.95f) * scaleMul;
                Vector3 vel = new Vector3(
                    dir * Random.Range(1.8f, 6.2f) * scaleMul,
                    Random.Range(4.2f, 8.8f) * scaleMul,
                    0f);

                float shade = Random.Range(0.75f, 1.15f);
                Color col = new Color(
                    Mathf.Clamp01(RockDebrisColor.r * shade),
                    Mathf.Clamp01(RockDebrisColor.g * shade),
                    Mathf.Clamp01(RockDebrisColor.b * shade),
                    RockDebrisColor.a);

                SpawnSlot(
                    SpriteKind.RockDebris,
                    pos,
                    Random.Range(0f, 360f),
                    new Vector3(s, s * Random.Range(0.75f, 1.15f), 1f),
                    new Vector3(s * 0.72f, s * 0.72f, 1f),
                    vel,
                    drag: 0.65f,
                    gravity: 22f,
                    angularVelocity: Random.Range(-420f, 420f),
                    duration: Random.Range(0.42f, 0.72f),
                    col,
                    SortingOrderImpact,
                    fadeInFraction: 0.03f,
                    fadeOutPower: 1.3f,
                    flicker: false);
            }
        }

        #endregion

        #region Pool Management

        private void SpawnSlot(
            SpriteKind kind,
            Vector3 worldPos,
            float zRotationDeg,
            Vector3 startScale,
            Vector3 endScale,
            Vector3 velocity,
            float drag,
            float gravity,
            float angularVelocity,
            float duration,
            Color baseColor,
            int sortingOrder,
            float fadeInFraction,
            float fadeOutPower,
            bool flicker)
        {
            if (pool == null || pool.Length == 0) return;

            int idx = AcquireSlotIndex();
            VfxSlot slot = pool[idx];

            slot.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            slot.transform.localRotation = Quaternion.Euler(0f, 0f, zRotationDeg);
            slot.transform.localScale = startScale;

            slot.active = true;
            slot.elapsed = 0f;
            slot.duration = Mathf.Max(0.05f, duration);
            slot.velocity = velocity;
            slot.drag = drag;
            slot.gravity = gravity;
            slot.angularVelocity = angularVelocity;
            slot.startScale = startScale;
            slot.endScale = endScale;
            slot.baseColor = baseColor;
            slot.fadeInFraction = Mathf.Clamp(fadeInFraction, 0.01f, 0.45f);
            slot.fadeOutPower = Mathf.Max(0.5f, fadeOutPower);
            slot.flicker = flicker;

            if (slot.renderer != null)
            {
                slot.renderer.sortingOrder = sortingOrder;
                slot.renderer.sprite = GetSpriteForKind(kind);
                slot.renderer.color = baseColor;
            }

            slot.gameObject.SetActive(true);
            pool[idx] = slot;
        }

        private Sprite GetSpriteForKind(SpriteKind kind)
        {
            switch (kind)
            {
                case SpriteKind.ShockwaveRing: return shockwaveRingSprite;
                case SpriteKind.LightningBolt: return lightningBoltSprite;
                case SpriteKind.RockDebris: return rockDebrisSprite;
                case SpriteKind.SlashArc: return slashArcSprite;
                case SpriteKind.GroundImpact: return GetTitanGroundImpactSprite();
                default: return softPuffSprite;
            }
        }

        private int AcquireSlotIndex()
        {
            for (int offset = 0; offset < pool.Length; offset++)
            {
                int idx = (nextPoolIndex + offset) % pool.Length;
                if (!pool[idx].active)
                {
                    nextPoolIndex = (idx + 1) % pool.Length;
                    return idx;
                }
            }

            int recycled = nextPoolIndex % pool.Length;
            nextPoolIndex = (recycled + 1) % pool.Length;
            return recycled;
        }

        private void Update()
        {
            if (!poolInitialized || pool == null) return;

            float dt = Time.deltaTime;
            for (int i = 0; i < pool.Length; i++)
            {
                if (!pool[i].active) continue;

                VfxSlot slot = pool[i];
                slot.elapsed += dt;
                float t = Mathf.Clamp01(slot.elapsed / slot.duration);

                if (t >= 1f)
                {
                    slot.active = false;
                    if (slot.gameObject != null)
                    {
                        slot.gameObject.SetActive(false);
                    }
                    pool[i] = slot;
                    continue;
                }

                if (slot.transform != null)
                {
                    if (slot.drag > 0f)
                    {
                        slot.velocity *= Mathf.Clamp01(1f - slot.drag * dt);
                    }
                    if (Mathf.Abs(slot.gravity) > 0.001f)
                    {
                        slot.velocity.y -= slot.gravity * dt;
                    }
                    slot.transform.position += slot.velocity * dt;

                    if (Mathf.Abs(slot.angularVelocity) > 0.01f)
                    {
                        slot.transform.Rotate(0f, 0f, slot.angularVelocity * dt);
                    }

                    float easeOut = 1f - (1f - t) * (1f - t);
                    slot.transform.localScale = Vector3.LerpUnclamped(slot.startScale, slot.endScale, easeOut);
                }

                if (slot.renderer != null)
                {
                    Color c = slot.baseColor;
                    float fadeIn = Mathf.Clamp01(t / slot.fadeInFraction);
                    float fadeOut = Mathf.Pow(1f - t, slot.fadeOutPower);
                    float alpha = slot.baseColor.a * fadeIn * fadeOut;
                    if (slot.flicker)
                    {
                        float pulse = 0.72f + 0.28f * Mathf.Sin(slot.elapsed * 95f + i * 2.1f);
                        alpha *= pulse;
                    }
                    c.a = Mathf.Clamp01(alpha);
                    slot.renderer.color = c;
                }

                pool[i] = slot;
            }
        }

        #endregion

        #region Procedural Sprite Generators

        private static void EnsureProceduralSprites()
        {
            if (softPuffSprite == null) softPuffSprite = CreateSoftPuffSprite();
            if (shockwaveRingSprite == null) shockwaveRingSprite = CreateShockwaveRingSprite();
            if (lightningBoltSprite == null) lightningBoltSprite = CreateLightningBoltSprite();
            if (rockDebrisSprite == null) rockDebrisSprite = CreateRockDebrisSprite();
            if (slashArcSprite == null) slashArcSprite = CreateSlashArcSprite();
            if (colossalShinSprite == null) colossalShinSprite = CreateColossalShinSprite();
        }

        private static Sprite CreateSoftPuffSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            Vector2[] lobes =
            {
                new Vector2( 0.00f,  0.04f),
                new Vector2(-0.26f, -0.05f),
                new Vector2( 0.26f, -0.04f),
                new Vector2( 0.03f, -0.22f),
                new Vector2(-0.12f,  0.22f)
            };
            float[] radii = { 0.48f, 0.36f, 0.36f, 0.34f, 0.32f };

            float invHalf = 2f / (size - 1f);
            for (int y = 0; y < size; y++)
            {
                float ny = y * invHalf - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * invHalf - 1f;
                    float density = 0f;

                    for (int l = 0; l < lobes.Length; l++)
                    {
                        float dx = (nx - lobes[l].x) / radii[l];
                        float dy = (ny - lobes[l].y) / radii[l];
                        float r2 = dx * dx + dy * dy;
                        if (r2 < 1f)
                        {
                            float falloff = 1f - r2;
                            density = Mathf.Max(density, falloff * falloff);
                        }
                    }

                    float edgeDist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edgeFade = edgeDist < 0.96f ? Mathf.Clamp01((0.96f - edgeDist) / 0.18f) : 0f;
                    float a = Mathf.Clamp01(density * edgeFade);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            runtimeTextures.Add(tex);

            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "TitanSoftPuff_Procedural";
            runtimeSprites.Add(sp);
            return sp;
        }

        private static Sprite CreateShockwaveRingSprite()
        {
            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            float invHalf = 2f / (size - 1f);
            const float ringRadius = 0.74f;
            const float ringHalfWidth = 0.20f;

            for (int y = 0; y < size; y++)
            {
                float ny = y * invHalf - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * invHalf - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float distFromRing = Mathf.Abs(r - ringRadius) / ringHalfWidth;
                    float ring = distFromRing < 1f ? Mathf.Pow(1f - distFromRing * distFromRing, 1.6f) : 0f;

                    // Crisp hot rim slightly toward outer edge
                    float hotDist = Mathf.Abs(r - (ringRadius + 0.03f)) / 0.07f;
                    float hotRim = hotDist < 1f ? Mathf.Pow(1f - hotDist, 2f) : 0f;

                    float edgeFade = r < 0.97f ? Mathf.Clamp01((0.97f - r) / 0.08f) : 0f;
                    float a = Mathf.Clamp01((ring * 0.85f + hotRim * 0.55f) * edgeFade);
                    float brightness = Mathf.Lerp(0.85f, 1.0f, hotRim);
                    pixels[y * size + x] = new Color(brightness, brightness, brightness, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            runtimeTextures.Add(tex);

            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "TitanShockwaveRing_Procedural";
            runtimeSprites.Add(sp);
            return sp;
        }

        private static Sprite CreateLightningBoltSprite()
        {
            const int width = 64;
            const int height = 256;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            // Deterministic jagged centerline for a crisp Attack-on-Titan sky bolt
            const int segments = 12;
            float[] nodes = new float[segments + 1];
            nodes[0] = 0f;
            nodes[segments] = 0f;
            float[] offsets = { 0f, -0.22f, 0.18f, -0.28f, 0.25f, -0.16f, 0.30f, -0.24f, 0.15f, -0.20f, 0.12f, -0.08f, 0f };
            for (int s = 0; s <= segments; s++)
            {
                nodes[s] = offsets[s];
            }

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                float segF = v * segments;
                int segIdx = Mathf.Min(segments - 1, Mathf.FloorToInt(segF));
                float segT = segF - segIdx;
                float centerX = Mathf.Lerp(nodes[segIdx], nodes[segIdx + 1], segT);

                // Taper cleanly only at very bottom and very top edges
                float yFadeBottom = Mathf.Clamp01(v / 0.04f);
                float yFadeTop = Mathf.Clamp01((1f - v) / 0.06f);
                float yFade = yFadeBottom * yFadeTop;

                for (int x = 0; x < width; x++)
                {
                    float nx = (x / (float)(width - 1)) * 2f - 1f;
                    float dist = Mathf.Abs(nx - centerX);

                    float core = Mathf.Clamp01(1f - dist / 0.14f);
                    core *= core;

                    float aura = Mathf.Clamp01(1f - dist / 0.58f);
                    aura = aura * aura * 0.65f;

                    float edgeFade = Mathf.Clamp01((0.96f - Mathf.Abs(nx)) / 0.12f);
                    float a = Mathf.Clamp01((core + aura) * yFade * edgeFade);
                    float whiteMix = Mathf.Clamp01(core * 1.15f);
                    pixels[y * width + x] = new Color(1f, Mathf.Lerp(0.88f, 1f, whiteMix), Mathf.Lerp(0.55f, 1f, whiteMix), a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            runtimeTextures.Add(tex);

            // Pivot at bottom-center (0.5, 0.0) so it anchors directly at Eren's feet and shoots upward into the sky
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.0f), 100f);
            sp.name = "TitanLightningBolt_Procedural";
            runtimeSprites.Add(sp);
            return sp;
        }

        private static Sprite CreateRockDebrisSprite()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            float invHalf = 2f / (size - 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = y * invHalf - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = x * invHalf - 1f;
                    float angle = Mathf.Atan2(ny, nx);
                    // Angular rock polygon radius modulation
                    float polyRadius = 0.72f
                        + 0.14f * Mathf.Cos(angle * 3f + 0.5f)
                        + 0.08f * Mathf.Sin(angle * 5f - 0.8f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    float a = r < polyRadius ? Mathf.Clamp01((polyRadius - r) / 0.12f) : 0f;
                    // Top-left facet highlight for 3D rock feel
                    float shade = Mathf.Clamp01(0.68f + (-nx * 0.22f + ny * 0.28f));
                    pixels[y * size + x] = new Color(shade, shade * 0.96f, shade * 0.92f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            runtimeTextures.Add(tex);

            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "TitanRockDebris_Procedural";
            runtimeSprites.Add(sp);
            return sp;
        }

        private static Sprite CreateSlashArcSprite()
        {
            const int width = 96;
            const int height = 48;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = (y / (float)(height - 1)) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x / (float)(width - 1)) * 2f - 1f;
                    // Curved crescent arc along X
                    float curveY = 0.42f * (1f - nx * nx) - 0.10f;
                    float thickness = Mathf.Lerp(0.06f, 0.44f, Mathf.Pow(Mathf.Clamp01(1f - nx * nx), 0.9f));
                    float dy = Mathf.Abs(ny - curveY) / Mathf.Max(0.05f, thickness);
                    float yProfile = dy < 1f ? Mathf.Pow(1f - dy * dy, 1.5f) : 0f;
                    float xProfile = Mathf.Pow(Mathf.Clamp01(1f - nx * nx), 0.85f);

                    float a = Mathf.Clamp01(xProfile * yProfile);
                    float core = dy < 0.45f ? 1f : 0.85f;
                    pixels[y * width + x] = new Color(core, core, core, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            runtimeTextures.Add(tex);

            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
            sp.name = "TitanSlashArc_Procedural";
            runtimeSprites.Add(sp);
            return sp;
        }

        /// <summary>
        /// Generates a towering anatomical Colossal Titan shin/upper-leg column matching FX_TitanFoot.png:
        /// dark charcoal/slate-gray muscle fibers, vertical tendon striations, crisp dark outer borders,
        /// subtle widening upward toward the knee/calf, and bottom-center pivot (0.5, 0.0).
        /// </summary>
        private static Sprite CreateColossalShinSprite()
        {
            const int width = 64;
            const int height = 256;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                // Slight anatomical taper: slightly narrower near ankle (v=0), subtly wider up the calf/shin
                float halfLegWidth = Mathf.Lerp(0.76f, 0.92f, Mathf.SmoothStep(0f, 1f, Mathf.Min(v * 1.4f, 1f)));

                for (int x = 0; x < width; x++)
                {
                    float nx = (x / (float)(width - 1)) * 2f - 1f;
                    float absX = Mathf.Abs(nx);

                    if (absX > halfLegWidth)
                    {
                        pixels[y * width + x] = Color.clear;
                        continue;
                    }

                    // Soft anti-aliased edge
                    float edgeAlpha = Mathf.Clamp01((halfLegWidth - absX) / 0.055f);
                    // Crisp dark outline matching FX_TitanFoot's black ink border
                    bool isOutline = (halfLegWidth - absX) < 0.095f;

                    float uLeg = nx / halfLegWidth; // [-1, 1] across leg width
                    // Anatomical muscle fibers & tendon bands matching FX_TitanFoot's dark charcoal palette
                    float shinBoneLight = Mathf.Clamp01(0.5f + uLeg * 0.45f); // slightly lighter on right/front side like FX_TitanFoot
                    float fiberWave = Mathf.Sin(uLeg * 15f + Mathf.Sin(v * 7f) * 0.6f) * 0.5f + 0.5f;
                    float deepStriation = Mathf.Pow(Mathf.Abs(Mathf.Sin(uLeg * 26f + v * 2.5f)), 4f);

                    // Left side darker muscle bundle, right side smoother slate shin (matching FX_TitanFoot.png)
                    float baseShade = Mathf.Lerp(0.11f, 0.28f, shinBoneLight);
                    float muscleMod = (uLeg < 0.15f) ? (-0.05f * fiberWave - 0.04f * deepStriation) : (-0.025f * deepStriation);
                    float shade = Mathf.Clamp(baseShade + muscleMod, 0.06f, 0.34f);

                    if (isOutline)
                    {
                        shade = 0.045f;
                    }

                    // Slight bottom feather only on the lowest 2 pixels so it tucks cleanly behind ankle
                    float bottomFade = Mathf.Clamp01(y / 3f);
                    pixels[y * width + x] = new Color(shade, shade, shade * 1.02f, edgeAlpha * bottomFade);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            runtimeTextures.Add(tex);

            // Pivot at bottom-center (0.5, 0.0), PPU = 64 -> 1.0 unit wide x 4.0 units tall base size
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.0f), 64f);
            sp.name = "ColossalTitanShin_Procedural";
            runtimeSprites.Add(sp);
            return sp;
        }

        #endregion
    }
}
