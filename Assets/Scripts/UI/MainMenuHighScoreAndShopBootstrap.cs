using System;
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
    /// 2) Gắn thanh mua/trang bị nhanh Item #4 (Tinh Chất Cuồng Nộ - RageElixir) tại runtime trong Shop
    ///    mà KHÔNG sửa MainMenu.unity hay UIManager.cs (bảo toàn 100% test F05_T1/F05_T2 và 0 xung đột merge).
    /// </summary>
    public class MainMenuHighScoreAndShopBootstrap : MonoBehaviour
    {
        private const string MAIN_MENU_SCENE_NAME = "MainMenu";
        private const BindingFlags NON_PUBLIC_INSTANCE = BindingFlags.Instance | BindingFlags.NonPublic;

        private static MainMenuHighScoreAndShopBootstrap instance;
        private static bool isQuitting;

        private Button highScoreButton;
        private Button rageBuyButton;
        private Button rageEquipQButton;
        private Button rageEquipEButton;
        private TMP_Text rageInfoText;
        private TMP_Text rageStatusText;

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
                EnsureRageElixirShopBar(shopPanel.transform);
            }

            SubscribeEconomyEvents();
            RefreshRageElixirShopBar();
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

        private void EnsureRageElixirShopBar(Transform shopTransform)
        {
            if (shopTransform == null) return;

            Transform existing = shopTransform.Find("RuntimeRageElixirShopBar");
            if (existing != null)
            {
                rageBuyButton = existing.Find("BuyRageElixirButton")?.GetComponent<Button>();
                rageEquipQButton = existing.Find("EquipRageQButton")?.GetComponent<Button>();
                rageEquipEButton = existing.Find("EquipRageEButton")?.GetComponent<Button>();
                rageInfoText = existing.Find("RageInfoText")?.GetComponent<TMP_Text>();
                rageStatusText = existing.Find("RageStatusText")?.GetComponent<TMP_Text>();
            }
            else
            {
                GameObject bar = new GameObject("RuntimeRageElixirShopBar", typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(shopTransform, false);

                RectTransform barRt = bar.GetComponent<RectTransform>();
                barRt.anchorMin = new Vector2(0.5f, 0f);
                barRt.anchorMax = new Vector2(0.5f, 0f);
                barRt.pivot = new Vector2(0.5f, 0f);
                barRt.anchoredPosition = new Vector2(0f, 26f);
                barRt.sizeDelta = new Vector2(920f, 64f);

                Image barImg = bar.GetComponent<Image>();
                Sprite cardSp = GlassHudTheme.LoadSprite("ModalCard_DarkGlass_Cyan.png");
                if (cardSp != null)
                {
                    GlassHudTheme.ApplySlicedSprite(barImg, cardSp, 920f, 64f, new Color(0.82f, 0.90f, 1f, 0.95f));
                }
                else
                {
                    barImg.color = new Color(0.06f, 0.11f, 0.20f, 0.92f);
                }
                barImg.raycastTarget = true;

                rageInfoText = CreatePositionedLabel(
                    bar.transform,
                    "RageInfoText",
                    "Vật phẩm #4: Tinh Chất Cuồng Nộ (+5 Nộ & +3 Nộ/s trong 20s)",
                    new Vector2(-215f, 10f),
                    new Vector2(460f, 26f),
                    17f,
                    GlassHudTheme.SciFiGoldPrimary,
                    TextAlignmentOptions.Left);

                rageStatusText = CreatePositionedLabel(
                    bar.transform,
                    "RageStatusText",
                    string.Empty,
                    new Vector2(-215f, -14f),
                    new Vector2(460f, 22f),
                    15f,
                    new Color(0.76f, 0.95f, 1f, 0.95f),
                    TextAlignmentOptions.Left);

                rageBuyButton = CreateBarActionButton(
                    bar.transform,
                    "BuyRageElixirButton",
                    "MUA",
                    new Vector2(130f, 0f),
                    new Vector2(140f, 42f),
                    new Color(0.14f, 0.56f, 0.34f, 1f));

                rageEquipQButton = CreateBarActionButton(
                    bar.transform,
                    "EquipRageQButton",
                    "GẮN Q",
                    new Vector2(270f, 0f),
                    new Vector2(110f, 42f),
                    new Color(0.18f, 0.42f, 0.72f, 1f));

                rageEquipEButton = CreateBarActionButton(
                    bar.transform,
                    "EquipRageEButton",
                    "GẮN E",
                    new Vector2(390f, 0f),
                    new Vector2(110f, 42f),
                    new Color(0.42f, 0.30f, 0.72f, 1f));
            }

            if (rageBuyButton != null)
            {
                rageBuyButton.onClick.RemoveListener(HandleBuyRageElixirClicked);
                rageBuyButton.onClick.AddListener(HandleBuyRageElixirClicked);
            }
            if (rageEquipQButton != null)
            {
                rageEquipQButton.onClick.RemoveListener(HandleEquipRageQClicked);
                rageEquipQButton.onClick.AddListener(HandleEquipRageQClicked);
            }
            if (rageEquipEButton != null)
            {
                rageEquipEButton.onClick.RemoveListener(HandleEquipRageEClicked);
                rageEquipEButton.onClick.AddListener(HandleEquipRageEClicked);
            }
        }

        private void SubscribeEconomyEvents()
        {
            if (InventoryManager.HasInstance)
            {
                InventoryManager.Instance.OnInventoryChanged -= HandleEconomyChanged;
                InventoryManager.Instance.OnInventoryChanged += HandleEconomyChanged;
            }
            if (CurrencyManager.HasInstance)
            {
                CurrencyManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                CurrencyManager.Instance.OnCoinsChanged += HandleCoinsChanged;
            }
        }

        private void UnsubscribeRuntimeBindings()
        {
            if (highScoreButton != null) highScoreButton.onClick.RemoveListener(HandleOpenHighScoreClicked);
            if (rageBuyButton != null) rageBuyButton.onClick.RemoveListener(HandleBuyRageElixirClicked);
            if (rageEquipQButton != null) rageEquipQButton.onClick.RemoveListener(HandleEquipRageQClicked);
            if (rageEquipEButton != null) rageEquipEButton.onClick.RemoveListener(HandleEquipRageEClicked);

            if (InventoryManager.HasInstance)
            {
                InventoryManager.Instance.OnInventoryChanged -= HandleEconomyChanged;
            }
            if (CurrencyManager.HasInstance)
            {
                CurrencyManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
            }

            highScoreButton = null;
            rageBuyButton = null;
            rageEquipQButton = null;
            rageEquipEButton = null;
            rageInfoText = null;
            rageStatusText = null;
        }

        private void HandleOpenHighScoreClicked()
        {
            Canvas rootCanvas = highScoreButton != null ? highScoreButton.GetComponentInParent<Canvas>() : null;
            if (rootCanvas == null) rootCanvas = FindAnyObjectByType<Canvas>();
            HighScoreModalUI.ShowOnCanvas(rootCanvas);
        }

        private void HandleBuyRageElixirClicked()
        {
            ShopManager shop = ShopManager.Instance != null ? ShopManager.Instance : FindAnyObjectByType<ShopManager>();
            if (shop != null)
            {
                shop.TryPurchaseItem(ConsumableItemType.RageElixir, out _);
            }
            RefreshRageElixirShopBar();
        }

        private void HandleEquipRageQClicked()
        {
            ShopManager shop = ShopManager.Instance != null ? ShopManager.Instance : FindAnyObjectByType<ShopManager>();
            if (shop != null)
            {
                shop.EquipSlotQ(ConsumableItemType.RageElixir);
            }
            RefreshRageElixirShopBar();
        }

        private void HandleEquipRageEClicked()
        {
            ShopManager shop = ShopManager.Instance != null ? ShopManager.Instance : FindAnyObjectByType<ShopManager>();
            if (shop != null)
            {
                shop.EquipSlotE(ConsumableItemType.RageElixir);
            }
            RefreshRageElixirShopBar();
        }

        private void HandleEconomyChanged()
        {
            RefreshRageElixirShopBar();
        }

        private void HandleCoinsChanged(int _)
        {
            RefreshRageElixirShopBar();
        }

        private void RefreshRageElixirShopBar()
        {
            if (rageInfoText == null && rageStatusText == null) return;

            InventoryManager inv = InventoryManager.Instance;
            ConsumableItemSO data = inv != null ? inv.GetItemData(ConsumableItemType.RageElixir) : null;
            string itemName = data != null && !string.IsNullOrWhiteSpace(data.itemName)
                ? data.itemName
                : "Tinh Chất Cuồng Nộ";
            int price = data != null ? Mathf.Max(0, data.price) : 55;
            int owned = inv != null ? inv.GetOwnedCount(ConsumableItemType.RageElixir) : 0;
            bool onQ = inv != null && inv.GetEquippedItem(InventoryManager.SLOT_Q) == ConsumableItemType.RageElixir;
            bool onE = inv != null && inv.GetEquippedItem(InventoryManager.SLOT_E) == ConsumableItemType.RageElixir;

            if (rageInfoText != null)
            {
                rageInfoText.text = $"{itemName}  —  Giá: {price} Xu  |  Sở hữu: {owned}";
            }
            if (rageStatusText != null)
            {
                string equipState = onQ && onE ? "Đang gắn: Q & E" : (onQ ? "Đang gắn: Ô Q" : (onE ? "Đang gắn: Ô E" : "Chưa gắn ô Q/E"));
                rageStatusText.text = $"+5 Nộ tức thì & +3 Nộ/s (20s)  |  {equipState}";
            }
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

        private static TMP_Text CreatePositionedLabel(
            Transform parent,
            string objName,
            string text,
            Vector2 pos,
            Vector2 size,
            float fontSize,
            Color color,
            TextAlignmentOptions align)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            GlassHudTheme.StyleTmpText(tmp, fontSize, color, true, true);
            return tmp;
        }

        private static Button CreateBarActionButton(
            Transform parent,
            string objName,
            string label,
            Vector2 pos,
            Vector2 size,
            Color tintColor)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            Sprite pill = GlassHudTheme.LoadSprite("PillBtn_GlassNeutral.png");
            if (pill != null)
            {
                GlassHudTheme.ApplySlicedSprite(img, pill, size.x, size.y, tintColor);
            }
            else
            {
                img.color = tintColor;
            }
            img.raycastTarget = true;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            CreateCenteredLabel(go.transform, "Label", label, 17f, Color.white);
            return btn;
        }
    }
}
