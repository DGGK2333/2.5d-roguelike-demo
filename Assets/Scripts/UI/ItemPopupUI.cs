using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 拾取弹窗：拿到道具时在下方浮出一张卡片，显示稀有度、类型与效果，2.2 秒后淡出。
    /// 自管理事件订阅，HUD 只负责创建一次。
    /// </summary>
    public class ItemPopupUI : MonoBehaviour
    {
        private const float HoldSeconds = 2.2f;   // 完全显示时长
        private const float FadeSeconds = 0.45f;  // 淡出时长
        private const float RiseSeconds = 0.16f;  // 浮起时长
        private const float DescWidth = 508f;     // 描述列宽（决定换行位置）
        private const float MinCardHeight = 138f;
        private const float MaxCardHeight = 268f;
        private static readonly Vector2 BasePos = new Vector2(0f, 156f);

        private RectTransform root;
        private CanvasGroup group;
        private Image border;
        private Text nameText;
        private Text descText;
        private Text tagText;

        private float shownAt = -999f;
        private bool bound;

        /// <summary>在给定 Canvas 下创建（HUD 调用一次）。</summary>
        public static ItemPopupUI Create(Transform parent)
        {
            var go = new GameObject("ItemPopup");
            go.transform.SetParent(parent, false);

            var rt = go.AddComponent<RectTransform>();
            UIFactory.Anchor(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), BasePos, new Vector2(560f, 138f));

            var popup = go.AddComponent<ItemPopupUI>();
            popup.root = rt;

            var cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
            popup.group = cg;

            // 外框用稀有度色，内层深底
            var card = UIFactory.CreateCard(go.transform, new Color(0.07f, 0.07f, 0.10f, 0.96f),
                Color.white, 2.5f);
            popup.border = card;
            var crt = card.rectTransform;
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var content = UIFactory.CreatePanel(card.transform, "Content");

            popup.nameText = UIFactory.CreateText(content, "", 26, Color.white, TextAnchor.MiddleLeft, true, true);
            UIFactory.Anchor(popup.nameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -20f), new Vector2(400f, 32f));

            popup.tagText = UIFactory.CreateText(content, "", 18,
                new Color(0.75f, 0.78f, 0.86f), TextAnchor.MiddleRight);
            UIFactory.Anchor(popup.tagText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -22f), new Vector2(140f, 26f));

            popup.descText = UIFactory.CreateText(content, "", 21,
                new Color(0.90f, 0.90f, 0.94f), TextAnchor.MiddleLeft);
            popup.descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            popup.descText.verticalOverflow = VerticalWrapMode.Overflow;
            UIFactory.Anchor(popup.descText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(22f, -60f), new Vector2(DescWidth, 60f));

            return popup;
        }

        private void OnEnable()
        {
            if (bound) return;
            EventManager.OnItemPickedUp.AddListener(Show);
            bound = true;
        }

        private void OnDisable()
        {
            if (!bound) return;
            EventManager.OnItemPickedUp.RemoveListener(Show);
            bound = false;
        }

        private void Show(ItemData item)
        {
            if (item == null || group == null) return;

            Color rarityColor = GameUtils.GetRarityColor(item.rarity);

            if (nameText != null)
            {
                nameText.text = item.itemName;
                nameText.color = rarityColor;
            }

            if (descText != null)
            {
                descText.text = item.description;

                // 卡片高度跟着描述走：固定 60px 的描述区会把三行文案截断（长效果说明很常见）
                float descHeight = Mathf.Max(descText.preferredHeight, 24f);
                float cardHeight = Mathf.Clamp(60f + descHeight + 16f, MinCardHeight, MaxCardHeight);
                if (root != null) root.sizeDelta = new Vector2(560f, cardHeight);
                descText.rectTransform.sizeDelta = new Vector2(DescWidth, descHeight);
            }
            if (tagText != null)
            {
                tagText.text = TypeLabel(item);
                tagText.color = TypeColor(item);
            }

            // 外框描边用稀有度色（内层深底保持高对比）
            if (border != null) border.color = rarityColor;

            shownAt = Time.unscaledTime;
        }

        private static string TypeLabel(ItemData item)
        {
            switch (item.itemType)
            {
                case ItemType.Active: return item.exclusive ? "专属 · 主动" : "主动";
                case ItemType.Consumable: return "消耗品";
                default: return "被动";
            }
        }

        private static Color TypeColor(ItemData item)
        {
            switch (item.itemType)
            {
                case ItemType.Active: return new Color(0.55f, 0.85f, 1f);
                case ItemType.Consumable: return new Color(0.6f, 0.95f, 0.6f);
                default: return new Color(0.85f, 0.85f, 0.9f);
            }
        }

        private void Update()
        {
            if (group == null || root == null) return;

            float t = Time.unscaledTime - shownAt;
            if (t > HoldSeconds + FadeSeconds)
            {
                if (group.alpha != 0f) group.alpha = 0f;
                return;
            }

            // 浮起：从下方轻微上移到基准位置
            float rise = Mathf.Lerp(-14f, 0f, Mathf.Clamp01(t / RiseSeconds));
            root.anchoredPosition = BasePos + new Vector2(0f, rise);

            // 淡出
            group.alpha = t < HoldSeconds
                ? Mathf.Clamp01(t / RiseSeconds)
                : Mathf.Clamp01(1f - (t - HoldSeconds) / FadeSeconds);
        }
    }
}
