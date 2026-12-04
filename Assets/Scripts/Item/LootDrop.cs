using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>掉落系统：金币或道具。</summary>
    public static class LootDrop
    {
        public static void DropFor(EnemyData data, Vector3 position)
        {
            if (data == null) return;
            if (data.isBoss)
            {
                CoinPickup.Spawn(position, Random.Range(10, 18));
                ItemPedestal.Create(position + new Vector3(2.5f, 0f, 0f), null);
                return;
            }

            int coins = Random.Range(data.minCoins, data.maxCoins + 1);
            coins = Mathf.Max(0, Mathf.RoundToInt(coins * CurseSystem.CoinMultiplier));
            if (coins > 0) CoinPickup.Spawn(position, coins);

            float luck = GameManager.Instance != null ? GameManager.Instance.Stats.Luck : 0f;
            float chance = Mathf.Clamp(data.itemDropChance + luck * 0.004f, 0f, 0.6f);
            if (Random.value < chance)
            {
                ItemPickup.Spawn(GameDatabase.RollItem(luck), position + new Vector3(0.6f, 0f, 0f));
            }
        }
    }

    /// <summary>金币拾取物。</summary>
    public class CoinPickup : MonoBehaviour
    {
        private int amount;
        private float life = 45f;
        private Vector3 basePos;
        private float phase;

        public static CoinPickup Spawn(Vector3 position, int amount)
        {
            var go = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                new Color(1f, 0.82f, 0.25f), null,
                position + Vector3.up * 0.4f, new Vector3(0.35f, 0.06f, 0.35f));
            go.name = "Coin";

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            var coin = go.AddComponent<CoinPickup>();
            coin.amount = Mathf.Max(1, amount);
            coin.basePos = go.transform.position;
            coin.phase = Random.value * Mathf.PI * 2f;
            return coin;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, 180f * Time.deltaTime, Space.World);
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 3f + phase) * 0.12f);

            life -= Time.deltaTime;
            if (life <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (GameManager.Instance != null) GameManager.Instance.Stats.AddCoins(amount);
            Destroy(gameObject);
        }

        /// <summary>磁力吸附：把半径内所有金币一次性收走，返回总面额（磁力抓取用）。</summary>
        public static int Vacuum(Vector3 center, float radius)
        {
            int total = 0;
            float sqr = radius * radius;

            foreach (var coin in Object.FindObjectsOfType<CoinPickup>())
            {
                if (coin == null) continue;
                if ((coin.transform.position - center).sqrMagnitude > sqr) continue;

                total += coin.amount;
                var flash = VisualFactory.CreateGlow(new Color(1f, 0.85f, 0.3f), null, 0.6f);
                if (flash != null)
                {
                    flash.transform.position = coin.transform.position;
                    Object.Destroy(flash, 0.2f);
                }
                Object.Destroy(coin.gameObject);
            }

            if (total > 0 && GameManager.Instance != null) GameManager.Instance.Stats.AddCoins(total);
            return total;
        }
    }
}
