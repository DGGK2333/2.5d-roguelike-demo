using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>道具基座上方的名称/价格标签（世界空间 TextMesh）。</summary>
    public class ItemLabel : MonoBehaviour
    {
        private TextMesh label;
        private Color baseColor;
        private bool highlighted;
        private string baseText;
        private string prompt = "[ F ] 拾取";

        public static ItemLabel Create(Transform parent, ItemData item, bool isShop, int price)
        {
            var go = new GameObject("ItemLabel");
            go.transform.SetParent(parent, false);

            var tm = go.AddComponent<TextMesh>();
            tm.font = UIFactory.Font;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 48;
            tm.characterSize = 0.06f;

            string name = item != null ? item.itemName : "???";
            string rarity = item != null ? RarityTag(item.rarity) : "";
            Color color = item != null ? GameUtils.GetRarityColor(item.rarity) : Color.white;

            // 非商店：名称 + 稀有度 + 效果说明，免得玩家盲拿
            string desc = !isShop && item != null && !string.IsNullOrEmpty(item.description)
                ? "\n" + item.description
                : "";
            // TextMesh 默认不开富文本，价格不能写 <25 金币>，否则尖括号会原样显示出来
            tm.text = (isShop ? $"{name}\n{price} 金币" : $"{name}\n{rarity}") + desc;
            tm.color = color;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;

            var comp = go.AddComponent<ItemLabel>();
            comp.label = tm;
            comp.baseColor = color;
            comp.baseText = tm.text;
            comp.prompt = isShop ? "[ F ] 购买" : "[ F ] 拾取";
            return comp;
        }

        private static string RarityTag(ItemRarity r) => r switch
        {
            ItemRarity.Common => "普通",
            ItemRarity.Uncommon => "罕见",
            ItemRarity.Rare => "稀有",
            ItemRarity.Epic => "史诗",
            ItemRarity.Legendary => "传说",
            _ => ""
        };

        public void Highlight(bool on)
        {
            if (highlighted == on) return;
            highlighted = on;

            if (label == null) return;
            label.text = on ? baseText + "\n" + prompt : baseText;
        }

        private static Camera cachedCamera;

        private void LateUpdate()
        {
            if (cachedCamera == null) cachedCamera = Camera.main;
            if (cachedCamera != null) transform.rotation = cachedCamera.transform.rotation;

            if (label == null) return;

            float bob = Mathf.Sin(Time.time * 2.4f) * 0.08f;
            transform.localPosition = new Vector3(0, 2.4f + bob, 0);

            float scale = highlighted ? 1.12f : 1f;
            transform.localScale = Vector3.one * scale;

            var c = baseColor;
            c.a = highlighted ? 1f : 0.85f;
            label.color = c;
        }
    }
}
