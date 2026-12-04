using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 道具基座：宝箱房 / 商店 / 诅咒房 / 陷阱房奖励共用。靠近按 E 拾取。
    /// </summary>
    public class ItemPedestal : MonoBehaviour
    {
        [SerializeField] private ItemData item;
        [SerializeField] private bool isShop;
        [SerializeField] private int price;
        [SerializeField] private float pickupRadius = 2.4f;

        /// <summary>归属房间（用于「拿走才算清房」的判定）。</summary>
        public DungeonRoom Owner;
        /// <summary>拾取时附加的诅咒。</summary>
        public CurseType? CurseToApply;

        private bool picked;
        private GameObject visual;
        private ItemLabel label;

        public static ItemPedestal Create(Vector3 position, Transform parent,
            bool isShop = false, int price = 0, ItemData specificItem = null)
        {
            var root = new GameObject("ItemPedestal");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = position;

            var pedestal = root.AddComponent<ItemPedestal>();
            pedestal.isShop = isShop;
            pedestal.price = price;
            pedestal.item = specificItem ?? GameDatabase.RollItem(
                GameManager.Instance != null ? GameManager.Instance.Stats.Luck : 0f);
            pedestal.Build();
            return pedestal;
        }

        private void Build()
        {
            var baseGo = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                new Color(0.28f, 0.28f, 0.32f), transform,
                new Vector3(0, 0.35f, 0), new Vector3(1.4f, 0.35f, 1.4f));
            baseGo.name = "PedestalBase";

            Color tint = item != null ? item.iconColor : Color.white;
            visual = VisualFactory.CreatePrimitive(PrimitiveType.Cube, tint, transform,
                new Vector3(0, 1.35f, 0), new Vector3(0.7f, 0.7f, 0.7f));
            visual.name = "ItemVisual";
            Destroy(visual.GetComponent<Collider>());

            // 有道具模型就换掉方块
            if (item != null && !string.IsNullOrEmpty(item.artKey))
            {
                var model = ArtLibrary.Spawn(ArtLibrary.Category.Items, item.artKey,
                    visual.transform, 0.55f, Vector3.zero);
                if (model != null)
                {
                    var r = visual.GetComponent<Renderer>();
                    if (r != null) r.enabled = false;
                }
            }

            if (CurseToApply.HasValue)
            {
                var aura = VisualFactory.CreateGlow(new Color(0.6f, 0.2f, 0.85f), transform, 1.5f);
                aura.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            }

            label = ItemLabel.Create(transform, item, isShop, price);
        }

        private void Update()
        {
            if (picked) return;

            if (visual != null)
            {
                visual.transform.Rotate(Vector3.up, 90f * Time.deltaTime, Space.Self);
                visual.transform.localPosition = new Vector3(0, 1.35f + Mathf.Sin(Time.time * 2f) * 0.12f, 0);
            }

            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;

            float dist = Vector3.Distance(player.transform.position, transform.position);
            bool near = dist <= pickupRadius;

            if (label != null) label.Highlight(near);

            if (near && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)))
            {
                TryPickup(player);
            }
        }

        private void TryPickup(GameObject player)
        {
            if (item == null) return;

            var inventory = player.GetComponent<PlayerInventory>();
            if (inventory == null) return;

            if (isShop)
            {
                var stats = GameManager.Instance != null ? GameManager.Instance.Stats : null;
                if (stats == null) return;
                if (stats.Coins < price)
                {
                    Toast.Show($"金币不足（需要 {price}）", new Color(1f, 0.5f, 0.45f));
                    Sfx.Play(SfxType.Deny, 0.6f);
                    return;
                }
                stats.AddCoins(-price);
            }

            inventory.AddItem(item);

            if (CurseToApply.HasValue && CurseSystem.Instance != null)
            {
                CurseSystem.Instance.Apply(CurseToApply.Value, 3);
            }

            picked = true;
            Sfx.Play(SfxType.Pickup, 0.7f);
            Toast.Show($"获得：{item.itemName}", GameUtils.GetRarityColor(item.rarity));

            if (Owner != null) Owner.NotifyPedestalTaken(this);

            Destroy(gameObject);
        }
    }
}
