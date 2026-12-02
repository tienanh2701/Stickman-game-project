using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using StickmanBeatEmUp.Core;
using StickmanBeatEmUp.CorePure.Entities.DTOs;
using StickmanBeatEmUp.Persistence;

namespace StickmanBeatEmUp.UI
{
    /// <summary>
    /// Hộp thoại Bảng Xếp Hạng / Thống Kê Top-10 HighScore đồng bộ phong cách Dark Glassmorphism.
    /// Hiển thị thành tích bền vững từ HighScoreManager theo bộ lọc Tất cả / Chiến dịch / Vô tận.
    /// </summary>
    public class HighScoreModalUI : MonoBehaviour
    {
        private static readonly Color ActiveTabTint = new Color(0.22f, 0.56f, 0.86f, 1f);
        private static readonly Color InactiveTabTint = new Color(0.14f, 0.24f, 0.38f, 0.94f);

        private TMP_Text boardBodyText;
        private TMP_Text summaryText;
        private Button filterAllBtn;
        private Button filterCampaignBtn;
        private Button filterEndlessBtn;
        private Button closeButton;
        private int? activeModeFilter;

        public bool IsOpen => gameObject.activeInHierarchy;

        public static HighScoreModalUI ShowOnCanvas(Canvas rootCanvas)
        {
            if (rootCanvas == null) return null;

            Transform existing = rootCanvas.transform.Find("RuntimeHighScoreModal");
            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                existing.SetAsLastSibling();
                HighScoreModalUI comp = existing.GetComponent<HighScoreModalUI>();
                if (comp != null) comp.RefreshScores(comp.activeModeFilter);
                return comp;
            }

            GameObject overlay = new GameObject(
                "RuntimeHighScoreModal",
                typeof(RectTransform),
                typeof(Image),
                typeof(HighScoreModalUI));
            overlay.transform.SetParent(rootCanvas.transform, false);

            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Image dim = overlay.GetComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.07f, 0.74f);
            dim.raycastTarget = true;

            HighScoreModalUI modal = overlay.GetComponent<HighScoreModalUI>();
            modal.BuildLayout();
            modal.RefreshScores(null);
            overlay.transform.SetAsLastSibling();
            return modal;
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            if (WasEscapePressedThisFrame())
            {
                Close();
            }
        }

        private void OnDestroy()
        {
            if (filterAllBtn != null) filterAllBtn.onClick.RemoveListener(HandleFilterAll);
            if (filterCampaignBtn != null) filterCampaignBtn.onClick.RemoveListener(HandleFilterCampaign);
            if (filterEndlessBtn != null) filterEndlessBtn.onClick.RemoveListener(HandleFilterEndless);
            if (closeButton != null) closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        private void BuildLayout()
        {
            GameObject card = new GameObject("HighScoreCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(transform, false);

            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(820f, 580f);

            Image cardImg = card.GetComponent<Image>();
            Sprite frame = GlassHudTheme.LoadSprite("ModalCard_DarkGlass_Cyan.png");
            if (frame != null)
            {
                GlassHudTheme.ApplySlicedSprite(cardImg, frame, 820f, 580f, Color.white);
            }
            else
            {
                cardImg.color = new Color(0.06f, 0.10f, 0.18f, 0.96f);
            }
            cardImg.raycastTarget = true;

            CreateLabel(
                card.transform,
                "Title",
                "BẢNG XẾP HẠNG TOP 10",
                new Vector2(0f, 232f),
                new Vector2(740f, 52f),
                34f,
                GlassHudTheme.SciFiGoldPrimary,
                TextAlignmentOptions.Center);

            filterAllBtn = CreateSmallButton(card.transform, "FilterAllBtn", "TẤT CẢ", new Vector2(-200f, 168f), InactiveTabTint);
            filterCampaignBtn = CreateSmallButton(card.transform, "FilterCampaignBtn", "CHIẾN DỊCH", new Vector2(0f, 168f), InactiveTabTint);
            filterEndlessBtn = CreateSmallButton(card.transform, "FilterEndlessBtn", "VÔ TẬN", new Vector2(200f, 168f), InactiveTabTint);

            filterAllBtn.onClick.AddListener(HandleFilterAll);
            filterCampaignBtn.onClick.AddListener(HandleFilterCampaign);
            filterEndlessBtn.onClick.AddListener(HandleFilterEndless);

            summaryText = CreateLabel(
                card.transform,
                "SummaryText",
                string.Empty,
                new Vector2(0f, 122f),
                new Vector2(740f, 28f),
                17f,
                new Color(0.75f, 0.94f, 1f, 0.95f),
                TextAlignmentOptions.Center);

            boardBodyText = CreateLabel(
                card.transform,
                "BoardBody",
                string.Empty,
                new Vector2(0f, -34f),
                new Vector2(740f, 300f),
                19f,
                Color.white,
                TextAlignmentOptions.TopLeft);

            closeButton = CreateSmallButton(
                card.transform,
                "CloseHighScoreButton",
                "ĐÓNG",
                new Vector2(0f, -234f),
                new Color(0.58f, 0.18f, 0.22f, 1f));
            closeButton.onClick.AddListener(HandleCloseClicked);
        }

        public void RefreshScores(int? modeFilter)
        {
            activeModeFilter = modeFilter;
            UpdateFilterTabVisuals();

            if (boardBodyText == null) return;

            List<HighScoreEntryDTO> scores = HighScoreManager.Instance != null
                ? HighScoreManager.Instance.GetTopScores(modeFilter)
                : new List<HighScoreEntryDTO>();

            if (summaryText != null)
            {
                string filterLabel = !modeFilter.HasValue
                    ? "Tất cả chế độ"
                    : (modeFilter.Value == (int)GameMode.Endless ? "Chế độ Vô tận" : "Chế độ Chiến dịch");
                summaryText.text = $"Bộ lọc: {filterLabel}  |  Tổng bản ghi hiển thị: {scores.Count}/10";
            }

            if (scores.Count == 0)
            {
                boardBodyText.alignment = TextAlignmentOptions.Center;
                boardBodyText.text = "Chưa có thành tích nào được ghi nhận.\nHãy hoàn thành 1 màn Chiến dịch hoặc Wave Vô tận!";
                return;
            }

            boardBodyText.alignment = TextAlignmentOptions.TopLeft;
            StringBuilder sb = new StringBuilder(512);
            sb.AppendLine("HẠNG  | NGƯỜI CHƠI       | CHẾ ĐỘ     | MỐC    | ĐIỂM    | THỜI GIAN");
            sb.AppendLine("---------------------------------------------------------------------");
            for (int i = 0; i < scores.Count; i++)
            {
                HighScoreEntryDTO e = scores[i];
                if (e == null) continue;
                string rawUser = string.IsNullOrWhiteSpace(e.username) ? "Guest" : e.username.Trim();
                string clippedUser = rawUser.Length > 16 ? rawUser.Substring(0, 16) : rawUser;
                string modeName = e.gameMode == (int)GameMode.Endless ? "Vô tận" : "Chiến dịch";
                string milestone = e.gameMode == (int)GameMode.Endless
                    ? $"W{e.worldOrWaveReached}"
                    : $"M{e.worldOrWaveReached}";
                sb.AppendFormat(
                    "#{0,-4} | {1,-16} | {2,-10} | {3,-6} | {4,-7} | {5:0.0}s\n",
                    i + 1,
                    clippedUser,
                    modeName,
                    milestone,
                    e.score,
                    e.clearTimeSeconds);
            }
            boardBodyText.text = sb.ToString();
        }

        private void UpdateFilterTabVisuals()
        {
            ApplyTabTint(filterAllBtn, !activeModeFilter.HasValue);
            ApplyTabTint(filterCampaignBtn, activeModeFilter.HasValue && activeModeFilter.Value == (int)GameMode.Campaign);
            ApplyTabTint(filterEndlessBtn, activeModeFilter.HasValue && activeModeFilter.Value == (int)GameMode.Endless);
        }

        private static void ApplyTabTint(Button button, bool isActive)
        {
            if (button == null) return;
            Image img = button.GetComponent<Image>();
            if (img != null)
            {
                img.color = isActive ? ActiveTabTint : InactiveTabTint;
            }
        }

        private void HandleFilterAll()
        {
            RefreshScores(null);
        }

        private void HandleFilterCampaign()
        {
            RefreshScores((int)GameMode.Campaign);
        }

        private void HandleFilterEndless()
        {
            RefreshScores((int)GameMode.Endless);
        }

        private void HandleCloseClicked()
        {
            Close();
        }

        private static bool WasEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private static TMP_Text CreateLabel(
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

        private static Button CreateSmallButton(
            Transform parent,
            string objName,
            string label,
            Vector2 pos,
            Color tintColor)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(176f, 46f);

            Image img = go.GetComponent<Image>();
            Sprite sp = GlassHudTheme.LoadSprite("PillBtn_GlassNeutral.png");
            if (sp != null)
            {
                GlassHudTheme.ApplySlicedSprite(img, sp, 176f, 46f, tintColor);
            }
            else
            {
                img.color = tintColor;
            }
            img.raycastTarget = true;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            CreateLabel(go.transform, "Label", label, Vector2.zero, new Vector2(166f, 40f), 18f, Color.white, TextAlignmentOptions.Center);
            return btn;
        }
    }
}
