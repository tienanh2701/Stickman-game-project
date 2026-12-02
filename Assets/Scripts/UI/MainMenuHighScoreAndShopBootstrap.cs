using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using StickmanBeatEmUp.Core;
using StickmanBeatEmUp.Economy;
using StickmanBeatEmUp.Items;

namespace StickmanBeatEmUp.UI
{
    /// <summary>
    /// Bộ khởi tạo UI runtime không xâm lấn cho MainMenu:
    /// 1) Gắn nút [XẾP HẠNG] (mở HighScoreModalUI) ở góc phải trên (dưới nút CÀI ĐẶT của TV1, không chồng lấn).
    /// 2) Nâng cấp danh sách Shop thành ScrollRect có thanh cuộn dọc + lăn chuột mượt (ScrollEventForwarder)
    ///    và tự sinh dòng vật phẩm thứ 4 chuẩn (ShopRow_RageElixir) đồng bộ 100% giao diện 3 dòng trên,
    ///    gắn icon thật Icon_RageElixir.png — KHÔNG sửa MainMenu.unity hay UIManager.cs (giữ xanh F05_T1 & F11_T1).
    /// </summary>
    public class MainMenuHighScoreAndShopBootstrap : MonoBehaviour
    {
        private const string MAIN_MENU_SCENE_NAME = "MainMenu";
        private const string RAGE_ELIXIR_ICON_RESOURCE = "Items/Sprites/Icon_RageElixir";
        private const string RAGE_ELIXIR_VFX_RESOURCE_PREFIX = "Items/Sprites/VFX_RageElixir_";
        private const BindingFlags NON_PUBLIC_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

        private static MainMenuHighScoreAndShopBootstrap instance;
        private static bool isQuitting;

        private Button highScoreButton;
        private ScrollRect shopScrollRect;
        private readonly List<UnityEngine.Object> runtimeLoadedAssets = new List<UnityEngine.Object>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            isQuitting = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (isQuitting || !Application.isPlaying) return;
            EnsureInstance();
        }

        private static void EnsureInstance()
        {
            if (instance != null || isQuitting) return;
            GameObject go = new GameObject(nameof(MainMenuHighScoreAndShopBootstrap));
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MainMenuHighScoreAndShopBootstrap>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            TryAttachForScene(SceneManager.GetActiveScene());
        }

        private void OnApplicationQuit()
        {
            isQuitting = true;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeRuntimeBindings();
            CleanupRuntimeAssets();
            if (instance == this)
            {
                instance = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode _)
        {
            UnsubscribeRuntimeBindings();
            TryAttachForScene(scene);
        }

        private void TryAttachForScene(Scene scene)
        {
            if (!Application.isPlaying) return;
            if (!string.Equals(scene.name, MAIN_MENU_SCENE_NAME, StringComparison.OrdinalIgnoreCase)) return;

            UIManager uiManager = FindAnyObjectByType<UIManager>();
            if (uiManager == null) return;

            GameObject mainMenuPanel = ReadPrivateField<GameObject>(uiManager, "mainMenuPanel");
            if (mainMenuPanel != null)
            {
                EnsureHighScoreButton(mainMenuPanel.transform);
            }

            GameObject shopPanel = ReadPrivateField<GameObject>(uiManager, "shopPanel");
            if (shopPanel != null)
            {
                UpgradeShopWithScrollAndRageElixirRow(shopPanel);
            }
        }

        private void EnsureHighScoreButton(Transform mainMenuTransform)
        {
            if (mainMenuTransform == null) return;

            Transform existing = mainMenuTransform.Find("MainMenuHighScoreButton");
            if (existing != null && existing.TryGetComponent(out Button existingBtn))
            {
                highScoreButton = existingBtn;
            }
            else
            {
                GameObject btnObj = new GameObject(
                    "MainMenuHighScoreButton",
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(Button));
                btnObj.transform.SetParent(mainMenuTransform, false);

                // Đặt ngay dưới nút MainMenuSettingsButton của TV1 (-36, -104, 204x58) để không chồng lấn
                RectTransform rt = btnObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-36f, -172f);
                rt.sizeDelta = new Vector2(204f, 54f);

                Image img = btnObj.GetComponent<Image>();
                Sprite pill = GlassHudTheme.LoadSprite("PillBtn_GlassNeutral.png");
                if (pill != null)
                {
                    GlassHudTheme.ApplySlicedSprite(img, pill, 204f, 54f, new Color(0.18f, 0.34f, 0.56f, 0.96f));
                }
                else
                {
                    img.color = new Color(0.14f, 0.24f, 0.42f, 0.94f);
                }
                img.raycastTarget = true;

                Button btn = btnObj.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };

                CreateCenteredLabel(btnObj.transform, "Label", "XẾP HẠNG", 20f, GlassHudTheme.SciFiGoldPrimary);
                highScoreButton = btn;
            }

            if (highScoreButton != null)
            {
                highScoreButton.onClick.RemoveListener(HandleOpenHighScoreClicked);
                highScoreButton.onClick.AddListener(HandleOpenHighScoreClicked);
            }
        }

        private void UpgradeShopWithScrollAndRageElixirRow(GameObject shopPanel)
        {
            if (shopPanel == null) return;

            ShopManager shopManager = shopPanel.GetComponent<ShopManager>();
            if (shopManager == null)
            {
                shopManager = ShopManager.Instance != null ? ShopManager.Instance : FindAnyObjectByType<ShopManager>();
            }
            if (shopManager == null) return;

            Transform rowsContainer = shopPanel.transform.Find("ShopRowsContainer");
            if (rowsContainer == null) return;

            // Đảm bảo RageElixirSO có đầy đủ icon & 4 frame VFX riêng từ Resources/Items/Sprites/
            Sprite rageIcon = ResolveRageElixirIcon();
            Sprite[] rageVfxFrames = ResolveRageElixirVfxFrames();
            InventoryManager inv = InventoryManager.Instance;
            if (inv != null)
            {
                ConsumableItemSO rageData = inv.GetItemData(ConsumableItemType.RageElixir);
                if (rageData != null)
                {
                    if (rageIcon != null)
                    {
                        rageData.icon = rageIcon;
                    }
                    if (rageVfxFrames != null && rageVfxFrames.Length == 4)
                    {
                        rageData.vfxFrames = rageVfxFrames;
                    }
                }
            }

            // Đã nâng cấp ScrollRect rồi -> chỉ refresh UI
            if (rowsContainer.Find("ShopScrollViewport") != null)
            {
                shopManager.RefreshShopUI();
                return;
            }

            // Thu thập các dòng hiện có (SenzuBean, SpinalFluid, UltraDivineWater) trước khi chuyển vào ScrollContent
            List<Transform> existingRows = new List<Transform>();
            for (int i = 0; i < rowsContainer.childCount; i++)
            {
                Transform child = rowsContainer.GetChild(i);
                if (child != null && child.name.StartsWith("ShopRow_", StringComparison.Ordinal))
                {
                    existingRows.Add(child);
                }
            }
            if (existingRows.Count == 0) return;

            // Tắt VerticalLayoutGroup trên ShopRowsContainer (giữ component để ShopManager.EnsureRowsLayoutContainer giữ đúng khung 1440x548)
            VerticalLayoutGroup oldVlg = rowsContainer.GetComponent<VerticalLayoutGroup>();
            if (oldVlg != null)
            {
                oldVlg.enabled = false;
            }

            RectTransform containerRt = rowsContainer.GetComponent<RectTransform>();
            if (containerRt != null)
            {
                containerRt.anchorMin = new Vector2(0.5f, 0.5f);
                containerRt.anchorMax = new Vector2(0.5f, 0.5f);
                containerRt.pivot = new Vector2(0.5f, 0.5f);
                containerRt.anchoredPosition = new Vector2(0f, -32f);
                containerRt.sizeDelta = new Vector2(1440f, 548f);
            }

            // 1. Tạo Viewport có RectMask2D và vùng nhận sự kiện cuộn chuột (raycastTarget = true)
            GameObject viewportObj = new GameObject("ShopScrollViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObj.transform.SetParent(rowsContainer, false);
            RectTransform viewportRt = viewportObj.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = Vector2.zero;

            Image viewportImg = viewportObj.GetComponent<Image>();
            viewportImg.color = new Color(0f, 0f, 0f, 0f);
            viewportImg.raycastTarget = true;

            // 2. Tạo Content tự co giãn chiều cao theo tổng số dòng vật phẩm
            GameObject contentObj = new GameObject(
                "ShopScrollContent",
                typeof(RectTransform),
                typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            contentObj.transform.SetParent(viewportObj.transform, false);

            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup contentVlg = contentObj.GetComponent<VerticalLayoutGroup>();
            contentVlg.spacing = 16f;
            contentVlg.padding = new RectOffset(0, 0, 2, 10);
            contentVlg.childAlignment = TextAnchor.UpperCenter;
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = false;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;

            ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 3. Chuyển 3 dòng có sẵn vào ShopScrollContent
            Transform templateRow = existingRows[existingRows.Count - 1];
            for (int i = 0; i < existingRows.Count; i++)
            {
                existingRows[i].SetParent(contentObj.transform, false);
                EnsureRowLayoutElement(existingRows[i].gameObject);
            }

            // 4. Nhân bản dòng mẫu tạo dòng thứ 4 chuẩn: ShopRow_RageElixir (gán đủ toàn bộ 12 trường kể cả Q/E & highlight)
            if (contentObj.transform.Find("ShopRow_RageElixir") == null && templateRow != null)
            {
                ShopItemRow templateDescriptor = FindTemplateRowDescriptor(shopManager, templateRow);
                GameObject rageRowObj = Instantiate(templateRow.gameObject, contentObj.transform, false);
                rageRowObj.name = "ShopRow_RageElixir";
                EnsureRowLayoutElement(rageRowObj);

                ShopItemRow rageRow = BuildShopRowDescriptor(
                    rageRowObj,
                    templateRow,
                    templateDescriptor,
                    ConsumableItemType.RageElixir,
                    rageIcon);
                AppendShopRowToManager(shopManager, rageRow);
            }

            // 5. Tạo thanh cuộn dọc (Scrollbar) đặt gọn bên phải danh sách trong ShopMainFrame
            Scrollbar verticalScrollbar = CreateVerticalScrollbar(shopPanel.transform, rowsContainer.GetSiblingIndex() + 1);

            // 6. Gắn ScrollRect dọc lên ShopRowsContainer
            shopScrollRect = rowsContainer.GetComponent<ScrollRect>();
            if (shopScrollRect == null)
            {
                shopScrollRect = rowsContainer.gameObject.AddComponent<ScrollRect>();
            }
            shopScrollRect.content = contentRt;
            shopScrollRect.viewport = viewportRt;
            shopScrollRect.horizontal = false;
            shopScrollRect.vertical = true;
            shopScrollRect.movementType = ScrollRect.MovementType.Clamped;
            shopScrollRect.inertia = true;
            shopScrollRect.decelerationRate = 0.135f;
            shopScrollRect.scrollSensitivity = 38f;
            shopScrollRect.verticalScrollbar = verticalScrollbar;
            shopScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // 7. Gắn ScrollEventForwarder lên mọi dòng & nút Mua để lăn chuột / kéo trượt mượt ở mọi vị trí
            AttachScrollForwarders(contentObj.transform, shopScrollRect);

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            shopScrollRect.verticalNormalizedPosition = 1f;
            shopManager.RefreshShopUI();
        }

        private static void EnsureRowLayoutElement(GameObject rowObj)
        {
            if (rowObj == null) return;
            LayoutElement le = rowObj.GetComponent<LayoutElement>();
            if (le == null) le = rowObj.AddComponent<LayoutElement>();
            le.preferredWidth = 1440f;
            le.preferredHeight = 168f;
            le.minHeight = 168f;
        }

        private static ShopItemRow FindTemplateRowDescriptor(ShopManager shopManager, Transform templateRow)
        {
            if (shopManager == null || templateRow == null) return null;

            FieldInfo rowsField = typeof(ShopManager).GetField("shopRows", NON_PUBLIC_INSTANCE);
            ShopItemRow[] rows = rowsField != null ? rowsField.GetValue(shopManager) as ShopItemRow[] : null;
            if (rows == null || rows.Length == 0) return null;

            for (int i = 0; i < rows.Length; i++)
            {
                ShopItemRow r = rows[i];
                if (r == null) continue;
                Transform owner = r.rowBackground != null
                    ? r.rowBackground.transform
                    : (r.buyButton != null ? r.buyButton.transform.parent : null);
                if (owner == templateRow)
                {
                    return r;
                }
            }

            return rows[rows.Length - 1];
        }

        private static ShopItemRow BuildShopRowDescriptor(
            GameObject rowObj,
            Transform templateRow,
            ShopItemRow templateDescriptor,
            ConsumableItemType itemType,
            Sprite iconSprite)
        {
            Transform rowTf = rowObj.transform;

            Image iconImg = ResolveClonedComponent(templateRow, templateDescriptor?.iconImage, rowTf)
                ?? rowTf.Find("IconFrame/ItemIcon")?.GetComponent<Image>();
            Text nameTxt = ResolveClonedComponent(templateRow, templateDescriptor?.nameText, rowTf)
                ?? rowTf.Find("NameText")?.GetComponent<Text>();
            Text priceTxt = ResolveClonedComponent(templateRow, templateDescriptor?.priceText, rowTf)
                ?? rowTf.Find("PriceText")?.GetComponent<Text>();
            Text ownedTxt = ResolveClonedComponent(templateRow, templateDescriptor?.ownedCountText, rowTf)
                ?? rowTf.Find("OwnedText")?.GetComponent<Text>();
            Button buyBtn = ResolveClonedComponent(templateRow, templateDescriptor?.buyButton, rowTf)
                ?? rowTf.Find("BuyButton")?.GetComponent<Button>();

            Button equipQBtn = ResolveClonedComponent(templateRow, templateDescriptor?.equipSlotQButton, rowTf)
                ?? FindChildComponentByNames<Button>(rowTf, "EquipSlotQButton", "EquipQButton", "SlotQButton");
            Button equipEBtn = ResolveClonedComponent(templateRow, templateDescriptor?.equipSlotEButton, rowTf)
                ?? FindChildComponentByNames<Button>(rowTf, "EquipSlotEButton", "EquipEButton", "SlotEButton");

            Text slotQTxt = ResolveClonedComponent(templateRow, templateDescriptor?.slotQButtonText, rowTf)
                ?? (equipQBtn != null ? equipQBtn.GetComponentInChildren<Text>(true) : null)
                ?? FindChildComponentByNames<Text>(rowTf, "SlotQButtonText", "EquipQText");
            Text slotETxt = ResolveClonedComponent(templateRow, templateDescriptor?.slotEButtonText, rowTf)
                ?? (equipEBtn != null ? equipEBtn.GetComponentInChildren<Text>(true) : null)
                ?? FindChildComponentByNames<Text>(rowTf, "SlotEButtonText", "EquipEText");

            GameObject eqQHighlight = ResolveClonedGameObject(templateRow, templateDescriptor?.equippedQHighlight, rowTf)
                ?? FindChildGameObjectByNames(rowTf, "EquippedQHighlight", "SlotQHighlight", "HighlightQ");
            GameObject eqEHighlight = ResolveClonedGameObject(templateRow, templateDescriptor?.equippedEHighlight, rowTf)
                ?? FindChildGameObjectByNames(rowTf, "EquippedEHighlight", "SlotEHighlight", "HighlightE");

            Image rowBg = rowObj.GetComponent<Image>();

            if (iconImg != null && iconSprite != null)
            {
                iconImg.sprite = iconSprite;
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
            }
            if (nameTxt != null)
            {
                nameTxt.text = "TINH CHẤT CUỒNG NỘ";
            }

            return new ShopItemRow
            {
                itemType = itemType,
                buyButton = buyBtn,
                equipSlotQButton = equipQBtn,
                equipSlotEButton = equipEBtn,
                iconImage = iconImg,
                nameText = nameTxt,
                priceText = priceTxt,
                ownedCountText = ownedTxt,
                slotQButtonText = slotQTxt,
                slotEButtonText = slotETxt,
                equippedQHighlight = eqQHighlight,
                equippedEHighlight = eqEHighlight,
                rowBackground = rowBg
            };
        }

        private static T ResolveClonedComponent<T>(Transform templateRoot, T templateComponent, Transform clonedRoot) where T : Component
        {
            if (templateRoot == null || templateComponent == null || clonedRoot == null) return null;
            Transform mapped = ResolveClonedTransform(templateRoot, templateComponent.transform, clonedRoot);
            return mapped != null ? mapped.GetComponent<T>() : null;
        }

        private static GameObject ResolveClonedGameObject(Transform templateRoot, GameObject templateObj, Transform clonedRoot)
        {
            if (templateRoot == null || templateObj == null || clonedRoot == null) return null;
            Transform mapped = ResolveClonedTransform(templateRoot, templateObj.transform, clonedRoot);
            return mapped != null ? mapped.gameObject : null;
        }

        private static Transform ResolveClonedTransform(Transform templateRoot, Transform templateTarget, Transform clonedRoot)
        {
            if (templateRoot == null || templateTarget == null || clonedRoot == null) return null;
            if (templateTarget == templateRoot) return clonedRoot;

            List<string> segments = new List<string>(4);
            Transform cursor = templateTarget;
            while (cursor != null && cursor != templateRoot)
            {
                segments.Add(cursor.name);
                cursor = cursor.parent;
            }
            if (cursor != templateRoot) return null;

            Transform current = clonedRoot;
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                current = current.Find(segments[i]);
                if (current == null) return null;
            }
            return current;
        }

        private static T FindChildComponentByNames<T>(Transform root, params string[] names) where T : Component
        {
            GameObject go = FindChildGameObjectByNames(root, names);
            return go != null ? go.GetComponent<T>() : null;
        }

        private static GameObject FindChildGameObjectByNames(Transform root, params string[] names)
        {
            if (root == null || names == null || names.Length == 0) return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int n = 0; n < names.Length; n++)
            {
                string expected = names[n];
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && string.Equals(all[i].name, expected, StringComparison.OrdinalIgnoreCase))
                    {
                        return all[i].gameObject;
                    }
                }
            }
            return null;
        }

        private static void AppendShopRowToManager(ShopManager shopManager, ShopItemRow newRow)
        {
            if (shopManager == null || newRow == null) return;

            FieldInfo rowsField = typeof(ShopManager).GetField("shopRows", NON_PUBLIC_INSTANCE);
            FieldInfo boundField = typeof(ShopManager).GetField("rowsBound", NON_PUBLIC_INSTANCE);
            MethodInfo bindMethod = typeof(ShopManager).GetMethod("BindRowButtons", NON_PUBLIC_INSTANCE);
            if (rowsField == null) return;

            ShopItemRow[] existing = rowsField.GetValue(shopManager) as ShopItemRow[];
            if (existing != null)
            {
                for (int i = 0; i < existing.Length; i++)
                {
                    if (existing[i] != null && existing[i].itemType == newRow.itemType)
                    {
                        existing[i] = newRow;
                        if (boundField != null) boundField.SetValue(shopManager, false);
                        bindMethod?.Invoke(shopManager, null);
                        return;
                    }
                }
            }

            int oldLen = existing != null ? existing.Length : 0;
            ShopItemRow[] expanded = new ShopItemRow[oldLen + 1];
            if (existing != null && oldLen > 0)
            {
                Array.Copy(existing, expanded, oldLen);
            }
            expanded[oldLen] = newRow;

            rowsField.SetValue(shopManager, expanded);
            if (boundField != null) boundField.SetValue(shopManager, false);
            bindMethod?.Invoke(shopManager, null);
        }

        private static Scrollbar CreateVerticalScrollbar(Transform shopPanelTransform, int siblingIndex)
        {
            Transform existing = shopPanelTransform.Find("ShopVerticalScrollbar");
            if (existing != null && existing.TryGetComponent(out Scrollbar existingBar))
            {
                return existingBar;
            }

            GameObject barObj = new GameObject("ShopVerticalScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            barObj.transform.SetParent(shopPanelTransform, false);
            barObj.transform.SetSiblingIndex(Mathf.Clamp(siblingIndex, 0, shopPanelTransform.childCount - 1));

            RectTransform barRt = barObj.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0.5f);
            barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.pivot = new Vector2(0.5f, 0.5f);
            barRt.anchoredPosition = new Vector2(746f, -32f);
            barRt.sizeDelta = new Vector2(16f, 548f);

            Image trackImg = barObj.GetComponent<Image>();
            trackImg.color = new Color(0.08f, 0.14f, 0.24f, 0.72f);
            trackImg.raycastTarget = true;

            GameObject slidingArea = new GameObject("SlidingArea", typeof(RectTransform));
            slidingArea.transform.SetParent(barObj.transform, false);
            RectTransform areaRt = slidingArea.GetComponent<RectTransform>();
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(2f, 4f);
            areaRt.offsetMax = new Vector2(-2f, -4f);

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handleObj.transform.SetParent(slidingArea.transform, false);
            RectTransform handleRt = handleObj.GetComponent<RectTransform>();
            handleRt.anchorMin = Vector2.zero;
            handleRt.anchorMax = Vector2.one;
            handleRt.offsetMin = Vector2.zero;
            handleRt.offsetMax = Vector2.zero;

            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.color = new Color(0.32f, 0.78f, 1f, 0.92f);
            handleImg.raycastTarget = true;

            Scrollbar scrollbar = barObj.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handleRt;
            scrollbar.targetGraphic = handleImg;
            scrollbar.size = 0.72f;
            scrollbar.value = 1f;
            return scrollbar;
        }

        private static void AttachScrollForwarders(Transform contentRoot, ScrollRect targetScrollRect)
        {
            if (contentRoot == null || targetScrollRect == null) return;

            for (int i = 0; i < contentRoot.childCount; i++)
            {
                Transform row = contentRoot.GetChild(i);
                if (row == null) continue;

                ScrollEventForwarder rowForwarder = row.GetComponent<ScrollEventForwarder>();
                if (rowForwarder == null) rowForwarder = row.gameObject.AddComponent<ScrollEventForwarder>();
                rowForwarder.Initialize(targetScrollRect);

                Button[] buttons = row.GetComponentsInChildren<Button>(true);
                for (int b = 0; b < buttons.Length; b++)
                {
                    if (buttons[b] == null) continue;
                    ScrollEventForwarder btnForwarder = buttons[b].GetComponent<ScrollEventForwarder>();
                    if (btnForwarder == null) btnForwarder = buttons[b].gameObject.AddComponent<ScrollEventForwarder>();
                    btnForwarder.Initialize(targetScrollRect);
                }
            }
        }

        private Sprite ResolveRageElixirIcon()
        {
            Sprite fromResources = Resources.Load<Sprite>(RAGE_ELIXIR_ICON_RESOURCE);
            if (fromResources != null) return fromResources;

            string diskPath = Path.Combine(Application.dataPath, "Resources", "Items", "Sprites", "Icon_RageElixir.png");
            return MenuSpriteLoaderHelper.TryCreateSpriteFromDisk(diskPath, Vector4.zero, runtimeLoadedAssets);
        }

        private Sprite[] ResolveRageElixirVfxFrames()
        {
            Sprite[] frames = new Sprite[4];
            for (int i = 0; i < frames.Length; i++)
            {
                Sprite sp = Resources.Load<Sprite>(RAGE_ELIXIR_VFX_RESOURCE_PREFIX + i);
                if (sp == null)
                {
                    string diskPath = Path.Combine(Application.dataPath, "Resources", "Items", "Sprites", $"VFX_RageElixir_{i}.png");
                    sp = MenuSpriteLoaderHelper.TryCreateSpriteFromDisk(diskPath, Vector4.zero, runtimeLoadedAssets);
                }
                if (sp == null)
                {
                    return null;
                }
                frames[i] = sp;
            }
            return frames;
        }

        private void UnsubscribeRuntimeBindings()
        {
            if (highScoreButton != null)
            {
                highScoreButton.onClick.RemoveListener(HandleOpenHighScoreClicked);
            }
            highScoreButton = null;
            shopScrollRect = null;
        }

        private void CleanupRuntimeAssets()
        {
            for (int i = 0; i < runtimeLoadedAssets.Count; i++)
            {
                if (runtimeLoadedAssets[i] != null)
                {
                    Destroy(runtimeLoadedAssets[i]);
                }
            }
            runtimeLoadedAssets.Clear();
        }

        private void HandleOpenHighScoreClicked()
        {
            Canvas rootCanvas = highScoreButton != null ? highScoreButton.GetComponentInParent<Canvas>() : null;
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            HighScoreModalUI.ShowOnCanvas(rootCanvas);
        }

        private static T ReadPrivateField<T>(object target, string fieldName) where T : class
        {
            if (target == null) return null;
            FieldInfo fi = target.GetType().GetField(fieldName, NON_PUBLIC_INSTANCE);
            return fi != null ? fi.GetValue(target) as T : null;
        }

        private static TMP_Text CreateCenteredLabel(Transform parent, string objName, string text, float fontSize, Color color)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            GlassHudTheme.StyleTmpText(tmp, fontSize, color, true, true);
            return tmp;
        }
    }
}
