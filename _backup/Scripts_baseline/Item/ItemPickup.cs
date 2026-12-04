using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>可拾取的道具物体（掉落用）。</summary>
    public class ItemPickup : MonoBehaviour
    {
        [SerializeField] private ItemData itemData;
        [SerializeField] private float pickupRadius = 1.8f;
        [SerializeField] private float rotateSpeed = 90f;

        private Vector3 basePos;
        private float phase;
        private float life = 60f;

        public static ItemPickup Spawn(ItemData data, Vector3 position)
        {
            Color tint = data != null ? data.iconColor : Color.white;
            var go = VisualFactory.CreatePrimitive(PrimitiveType.Cube, tint, null,
                position + Vector3.up * 0.8f, new Vector3(0.55f, 0.55f, 0.55f));
            go.name = data != null ? data.itemName : "Item";

            var col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            var pickup = go.AddComponent<ItemPickup>();
            pickup.itemData = data;
            pickup.basePos = go.transform.position;
            pickup.phase = Random.value * Mathf.PI * 2f;
            return pickup;
        }

        public void SetItemData(ItemData data) => itemData = data;

        private void Update()
        {
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2f + phase) * 0.1f);

            // 靠近时放大提示
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                float dist = Vector3.Distance(player.transform.position, transform.position);
                float target = dist <= pickupRadius ? 1.25f : 1f;
                transform.localScale = Vector3.Lerp(transform.localScale,
                    new Vector3(0.55f, 0.55f, 0.55f) * target, 10f * Time.deltaTime);
            }

            life -= Time.deltaTime;
            if (life <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            var inventory = other.GetComponent<PlayerInventory>();
            if (inventory == null || itemData == null) return;

            inventory.AddItem(itemData);
            EventManager.OnItemPickedUp.Invoke(itemData);
            Toast.Show($"获得：{itemData.itemName}", GameUtils.GetRarityColor(itemData.rarity));
            Destroy(gameObject);
        }
    }
}
