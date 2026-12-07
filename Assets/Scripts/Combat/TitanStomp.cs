using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StickmanBeatEmUp.Audio;
using StickmanBeatEmUp.Core;
using StickmanBeatEmUp.Level;
using StickmanGame.VFX;

namespace StickmanBeatEmUp.Combat
{
    /// <summary>
    /// Gót chân Titan khổng lồ giẫm ngang màn hình (Combo Đặc Biệt Eren Titan Dash + I)
    /// Quét sạch toàn bộ kẻ thù trong phạm vi với hiệu ứng chấn động mạnh
    /// </summary>
    public class TitanStomp : MonoBehaviour
    {
        [Header("Stomp Attack Settings")]
        [SerializeField] private float damage = 35f;
        [SerializeField] private Vector2 stompAreaSize = new Vector2(3.8f, 6f);
        [SerializeField] private LayerMask targetLayer;
        [SerializeField] private float delayBeforeHit = 0.14f;
        [SerializeField] private float stompScale = 1.15f;

        [Header("Colossal Leg Proportions")]
        [Tooltip("Tỉ lệ kéo giãn dọc nhẹ cho chân Colossal Titan vươn cao quá đỉnh màn hình")]
        [SerializeField] private float footVerticalStretch = 1.35f;

        [Header("Visual & Camera Shake FX")]
        [SerializeField] private GameObject impactVfxPrefab;

        private GameObject attacker;
        private Vector3 landingPosition;
        private Coroutine stompCoroutine;
        private SpriteRenderer spriteRenderer;
        private float currentScaleRatio = 1f;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            ApplyUnifiedColossalLegSprite();
        }

        private void ApplyUnifiedColossalLegSprite()
        {
            if (spriteRenderer == null) return;

            Sprite unifiedLeg = TitanCombatVfx.GetColossalLegSprite();
            if (unifiedLeg != null)
            {
                spriteRenderer.sprite = unifiedLeg;
            }

            // Remove any legacy procedural upper-leg cylinder if present
            Transform legacyUpper = transform.Find("ColossalUpperLeg");
            if (legacyUpper != null)
            {
                Destroy(legacyUpper.gameObject);
            }
        }

        public void Setup(float customDamage, LayerMask mask, GameObject source)
        {
            Setup(customDamage, mask, source, stompAreaSize, delayBeforeHit, stompScale, 0f, false, 1f);
        }

        public void Setup(float customDamage, LayerMask mask, GameObject source, Vector2 customAreaSize, float customDelay, float customScale)
        {
            Setup(customDamage, mask, source, customAreaSize, customDelay, customScale, 0f, false, 1f);
        }

        public void Setup(
            float customDamage,
            LayerMask mask,
            GameObject source,
            Vector2 customAreaSize,
            float customDelay,
            float customScale,
            float tiltDegrees,
            bool flipHorizontal,
            float thicknessMultiplier = 1f)
        {
            CancelInvoke(nameof(ExecuteStomp));
            if (stompCoroutine != null)
            {
                StopCoroutine(stompCoroutine);
                stompCoroutine = null;
            }

            damage = customDamage;
            targetLayer = mask;
            attacker = source;
            stompAreaSize = customAreaSize;
            delayBeforeHit = Mathf.Max(0.05f, customDelay);
            stompScale = customScale > 0f ? customScale : 1.15f;
            currentScaleRatio = Mathf.Clamp(stompScale / 1.15f, 0.75f, 1.45f);

            ApplyUnifiedColossalLegSprite();

            float spriteHeight = (spriteRenderer != null && spriteRenderer.sprite != null && spriteRenderer.sprite.bounds.size.y > 0.1f)
                ? spriteRenderer.sprite.bounds.size.y
                : 7.68f;
            float neededHeight = 12.0f;
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float camTopY = cam.transform.position.y + cam.orthographicSize;
                neededHeight = Mathf.Max(neededHeight, (camTopY - transform.position.y) + 2.5f);
            }
            float minScaleY = neededHeight / spriteHeight;
            float scaleY = Mathf.Max(stompScale * footVerticalStretch, minScaleY);

            float safeThickness = Mathf.Clamp(thicknessMultiplier, 0.75f, 1.35f);
            float signX = flipHorizontal ? -1f : 1f;
            transform.localScale = new Vector3(
                signX * stompScale * safeThickness,
                scaleY,
                1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, tiltDegrees);
            landingPosition = transform.position;

            SetVisualAlpha(1f);

            stompCoroutine = StartCoroutine(StompLifecycleRoutine());
        }

        private void SetVisualAlpha(float alpha)
        {
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = alpha;
                spriteRenderer.color = c;
            }
        }

        private IEnumerator StompLifecycleRoutine()
        {
            float dropHeight = 10.5f;
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float camTopY = cam.transform.position.y + cam.orthographicSize;
                dropHeight = Mathf.Max(dropHeight, (camTopY - landingPosition.y) + 3.5f);
            }

            // Drop along the leg's slight tilt axis so the stomp looks physically grounded
            Vector3 dropAxis = transform.up;
            Vector3 dropStart = landingPosition + dropAxis * dropHeight;
            transform.position = dropStart;

            float elapsed = 0f;
            while (elapsed < delayBeforeHit)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / delayBeforeHit);
                float eased = t * t * t; // Gia tốc rơi xuống nặng nề như chân Titan khổng lồ
                transform.position = Vector3.Lerp(dropStart, landingPosition, eased);
                yield return null;
            }

            transform.position = landingPosition;
            ExecuteStomp();

            // Giữ gót chân hiển thị ngắn rồi mờ dần
            yield return new WaitForSeconds(0.28f);

            float fadeTime = 0.25f;
            float fadeElapsed = 0f;
            while (fadeElapsed < fadeTime)
            {
                fadeElapsed += Time.deltaTime;
                float a = Mathf.Lerp(1f, 0f, fadeElapsed / fadeTime);
                SetVisualAlpha(a);
                yield return null;
            }

            stompCoroutine = null;
            Destroy(gameObject);
        }

        private void ExecuteStomp()
        {
            // Pivot of FX_ColossalTitanLeg is bottom-center (0.5, 0.0), so landingPosition IS the ground contact point
            Vector3 impactGroundPos = new Vector3(landingPosition.x, landingPosition.y, 0f);

            if (impactVfxPrefab != null)
            {
                GameObject vfx = Instantiate(impactVfxPrefab, impactGroundPos, Quaternion.identity);
                Destroy(vfx, 1.0f);
            }

            TitanCombatVfx.SpawnColossalStompImpact(impactGroundPos, currentScaleRatio);

            CameraFollowBeatEmUp.Instance?.Shake(0.18f, 0.22f * currentScaleRatio);
            if (Application.isPlaying)
            {
                AudioManager.Instance?.PlaySfxByResourceName("Eren/eren_dashI_rumbling_stomp", 0.85f, 0.09f);
            }

            // Quét toàn bộ kẻ thù trong phạm vi giẫm của bàn chân Titan (tính từ mặt đất lên trên)
            Vector2 stompBoxCenter = new Vector2(landingPosition.x, landingPosition.y + stompAreaSize.y * 0.5f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(stompBoxCenter, stompAreaSize, 0f, targetLayer);
            HashSet<IDamageable> damaged = new HashSet<IDamageable>();

            foreach (var col in hits)
            {
                IDamageable target = col.GetComponent<IDamageable>() ?? col.GetComponentInParent<IDamageable>();
                if (target != null && !target.IsDead && !damaged.Contains(target))
                {
                    if (attacker != null && target.Transform.gameObject == attacker) continue;

                    damaged.Add(target);

                    DamageData dData = new DamageData(
                        damage,
                        new Vector2(0f, 12f), // Đập dẹp / hất tung mạnh
                        AttackType.Combo_DashI,
                        true,
                        attacker
                    );

                    target.TakeDamage(dData);
                    StickmanBeatEmUp.Characters.BaseCharacter.NotifyAttackerHit(attacker, AttackType.Combo_DashI, target);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireCube(transform.position, stompAreaSize);
        }
    }
}
