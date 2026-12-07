using UnityEngine;

namespace StickmanGame.VFX
{
    /// <summary>
    /// Lightweight crimson silhouette outline VFX tightly hugging a character's live sprite during Kaioken.
    /// Maintains an 8-direction crisp inner outline ring behind the character (sortingOrder - 1) plus
    /// a subtle 4-direction outer crimson energy rim (sortingOrder - 2), synced in LateUpdate with zero GC allocations.
    /// </summary>
    public class KaiokenOutlineVfx : MonoBehaviour
    {
        private const int InnerRingCount = 8;
        private const int OuterRimCount = 4;
        private const float Diag = 0.70710678f;

        private static readonly Vector2[] InnerDirections =
        {
            new Vector2( 1f,    0f),
            new Vector2( Diag,  Diag),
            new Vector2( 0f,    1f),
            new Vector2(-Diag,  Diag),
            new Vector2(-1f,    0f),
            new Vector2(-Diag, -Diag),
            new Vector2( 0f,   -1f),
            new Vector2( Diag, -Diag)
        };

        private static readonly Vector2[] OuterDirections =
        {
            new Vector2( Diag,  Diag),
            new Vector2(-Diag,  Diag),
            new Vector2(-Diag, -Diag),
            new Vector2( Diag, -Diag)
        };

        [Header("Outline Geometry")]
        [SerializeField] private float innerOutlineThickness = 0.038f;
        [SerializeField] private float outerRimThickness = 0.072f;

        [Header("Crimson Pulse")]
        [SerializeField] private Color innerOutlineColor = new Color(1f, 0.12f, 0.12f, 0.94f);
        [SerializeField] private Color outerRimColor = new Color(1f, 0.08f, 0.08f, 0.34f);
        [SerializeField] private float pulseSpeed = 12f;
        [SerializeField] private float innerAlphaPulse = 0.06f;
        [SerializeField] private float outerAlphaPulse = 0.14f;
        [SerializeField] private float thicknessPulseAmplitude = 0.12f;

        private static Material sharedSilhouetteMaterial;

        private SpriteRenderer targetRenderer;
        private GameObject outlineRoot;
        private SpriteRenderer[] innerRenderers;
        private Transform[] innerTransforms;
        private SpriteRenderer[] outerRenderers;
        private Transform[] outerTransforms;
        private bool isInitialized;
        private bool isActive;
        private bool renderersVisible;

        public bool IsActive => isActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sharedSilhouetteMaterial = null;
        }

        /// <summary>
        /// Initializes the outline ring for the given target SpriteRenderer. Safe to call multiple times.
        /// </summary>
        public void Initialize(SpriteRenderer target)
        {
            if (target == null) return;

            if (isInitialized && targetRenderer == target && outlineRoot != null)
            {
                return;
            }

            if (outlineRoot != null)
            {
                Destroy(outlineRoot);
                outlineRoot = null;
            }

            targetRenderer = target;
            Material silhouetteMat = GetSilhouetteMaterial();

            outlineRoot = new GameObject("KaiokenOutlineRoot");
            outlineRoot.transform.SetParent(targetRenderer.transform, false);
            outlineRoot.transform.localPosition = Vector3.zero;
            outlineRoot.transform.localRotation = Quaternion.identity;
            outlineRoot.transform.localScale = Vector3.one;

            innerRenderers = new SpriteRenderer[InnerRingCount];
            innerTransforms = new Transform[InnerRingCount];
            for (int i = 0; i < InnerRingCount; i++)
            {
                GameObject seg = new GameObject($"KaiokenOutline_{i}");
                Transform segTr = seg.transform;
                segTr.SetParent(outlineRoot.transform, false);
                segTr.localPosition = new Vector3(
                    InnerDirections[i].x * innerOutlineThickness,
                    InnerDirections[i].y * innerOutlineThickness,
                    0f);
                segTr.localRotation = Quaternion.identity;
                segTr.localScale = Vector3.one;

                SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
                if (silhouetteMat != null)
                {
                    sr.sharedMaterial = silhouetteMat;
                }
                sr.sortingLayerID = targetRenderer.sortingLayerID;
                sr.sortingOrder = targetRenderer.sortingOrder - 1;
                sr.color = innerOutlineColor;
                sr.enabled = false;

                innerRenderers[i] = sr;
                innerTransforms[i] = segTr;
            }

            outerRenderers = new SpriteRenderer[OuterRimCount];
            outerTransforms = new Transform[OuterRimCount];
            for (int i = 0; i < OuterRimCount; i++)
            {
                GameObject seg = new GameObject($"KaiokenOuterRim_{i}");
                Transform segTr = seg.transform;
                segTr.SetParent(outlineRoot.transform, false);
                segTr.localPosition = new Vector3(
                    OuterDirections[i].x * outerRimThickness,
                    OuterDirections[i].y * outerRimThickness,
                    0f);
                segTr.localRotation = Quaternion.identity;
                segTr.localScale = Vector3.one;

                SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
                if (silhouetteMat != null)
                {
                    sr.sharedMaterial = silhouetteMat;
                }
                sr.sortingLayerID = targetRenderer.sortingLayerID;
                sr.sortingOrder = targetRenderer.sortingOrder - 2;
                sr.color = outerRimColor;
                sr.enabled = false;

                outerRenderers[i] = sr;
                outerTransforms[i] = segTr;
            }

            isInitialized = true;
            renderersVisible = false;
            outlineRoot.SetActive(isActive);

            if (isActive)
            {
                SyncOutlineImmediate();
            }
        }

        /// <summary>
        /// Immediately activates or deactivates the Kaioken red outline VFX.
        /// </summary>
        public void SetActive(bool active)
        {
            isActive = active;

            if (!isInitialized)
            {
                if (!active) return;
                if (targetRenderer == null)
                {
                    targetRenderer = GetComponent<SpriteRenderer>();
                    if (targetRenderer == null)
                    {
                        targetRenderer = GetComponentInChildren<SpriteRenderer>();
                    }
                }
                if (targetRenderer != null)
                {
                    Initialize(targetRenderer);
                }
                if (!isInitialized) return;
            }

            if (outlineRoot != null)
            {
                outlineRoot.SetActive(active);
            }

            if (active)
            {
                SyncOutlineImmediate();
            }
            else
            {
                SetRenderersEnabled(false);
            }
        }

        private void OnDisable()
        {
            isActive = false;
            SetRenderersEnabled(false);
            if (outlineRoot != null)
            {
                outlineRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (outlineRoot != null)
            {
                Destroy(outlineRoot);
                outlineRoot = null;
            }
            innerRenderers = null;
            innerTransforms = null;
            outerRenderers = null;
            outerTransforms = null;
            isInitialized = false;
            isActive = false;
        }

        private void LateUpdate()
        {
            if (!isActive || !isInitialized) return;
            SyncOutlineImmediate();
        }

        private void SyncOutlineImmediate()
        {
            if (targetRenderer == null || innerRenderers == null || outerRenderers == null)
            {
                return;
            }

            Sprite currentSprite = targetRenderer.sprite;
            bool shouldShow = currentSprite != null && targetRenderer.enabled && targetRenderer.gameObject.activeInHierarchy;
            if (!shouldShow)
            {
                if (renderersVisible)
                {
                    SetRenderersEnabled(false);
                }
                return;
            }

            if (!renderersVisible)
            {
                SetRenderersEnabled(true);
            }

            bool flipX = targetRenderer.flipX;
            bool flipY = targetRenderer.flipY;
            int sortingLayerId = targetRenderer.sortingLayerID;
            int innerSortingOrder = targetRenderer.sortingOrder - 1;
            int outerSortingOrder = targetRenderer.sortingOrder - 2;
            float targetAlpha = targetRenderer.color.a;

            // Subtle high-energy Kaioken crimson pulse (zero allocations)
            float wave = Mathf.Sin(Time.time * pulseSpeed);
            float innerRadius = innerOutlineThickness * (1f + wave * thicknessPulseAmplitude);
            float outerRadius = outerRimThickness * (1f + wave * (thicknessPulseAmplitude * 1.35f));

            Color innerCol = innerOutlineColor;
            innerCol.a = Mathf.Clamp01(innerOutlineColor.a + wave * innerAlphaPulse) * targetAlpha;

            Color outerCol = outerRimColor;
            outerCol.a = Mathf.Clamp01(outerRimColor.a + wave * outerAlphaPulse) * targetAlpha;

            for (int i = 0; i < InnerRingCount; i++)
            {
                SpriteRenderer sr = innerRenderers[i];
                if (sr == null) continue;

                sr.sprite = currentSprite;
                sr.flipX = flipX;
                sr.flipY = flipY;
                sr.sortingLayerID = sortingLayerId;
                sr.sortingOrder = innerSortingOrder;
                sr.color = innerCol;

                Transform tr = innerTransforms[i];
                if (tr != null)
                {
                    tr.localPosition = new Vector3(
                        InnerDirections[i].x * innerRadius,
                        InnerDirections[i].y * innerRadius,
                        0f);
                }
            }

            for (int i = 0; i < OuterRimCount; i++)
            {
                SpriteRenderer sr = outerRenderers[i];
                if (sr == null) continue;

                sr.sprite = currentSprite;
                sr.flipX = flipX;
                sr.flipY = flipY;
                sr.sortingLayerID = sortingLayerId;
                sr.sortingOrder = outerSortingOrder;
                sr.color = outerCol;

                Transform tr = outerTransforms[i];
                if (tr != null)
                {
                    tr.localPosition = new Vector3(
                        OuterDirections[i].x * outerRadius,
                        OuterDirections[i].y * outerRadius,
                        0f);
                }
            }
        }

        private void SetRenderersEnabled(bool enabledState)
        {
            renderersVisible = enabledState;

            if (innerRenderers != null)
            {
                for (int i = 0; i < innerRenderers.Length; i++)
                {
                    if (innerRenderers[i] != null)
                    {
                        innerRenderers[i].enabled = enabledState;
                    }
                }
            }

            if (outerRenderers != null)
            {
                for (int i = 0; i < outerRenderers.Length; i++)
                {
                    if (outerRenderers[i] != null)
                    {
                        outerRenderers[i].enabled = enabledState;
                    }
                }
            }
        }

        private static Material GetSilhouetteMaterial()
        {
            if (sharedSilhouetteMaterial == null)
            {
                Shader shader = Shader.Find("GUI/Text Shader");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader != null)
                {
                    sharedSilhouetteMaterial = new Material(shader);
                    sharedSilhouetteMaterial.name = "KaiokenOutlineSilhouette_Mat";
                    sharedSilhouetteMaterial.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            return sharedSilhouetteMaterial;
        }
    }
}
