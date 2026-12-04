using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 陷阱房：地刺持续循环起落，中央有奖励基座。拿走奖励才算清房。
    /// </summary>
    public class TrapRoom : MonoBehaviour
    {
        private DungeonRoom room;
        private readonly List<GameObject> spikes = new List<GameObject>();

        public static void Build(DungeonRoom owner)
        {
            var comp = owner.gameObject.AddComponent<TrapRoom>();
            comp.room = owner;

            Vector3 center = owner.Center;

            // 环形 + 内环两层地刺，中央留出通道
            comp.SpawnRing(center, 6.5f, 10, 0.35f);
            comp.SpawnRing(center, 3.6f, 8, 1.4f);

            // 随机补几枚
            for (int i = 0; i < 5; i++)
            {
                Vector2 p = Random.insideUnitCircle * (RoomBuilder.RoomHalf - 3f);
                comp.SpawnSpike(center + new Vector3(p.x, 0f, p.y));
            }

            // 中央奖励
            var pedestal = ItemPedestal.Create(center, owner.transform, false, 0, null);
            owner.RegisterPedestal(pedestal);
        }

        private void SpawnRing(Vector3 center, float radius, int count, float phaseOffset)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = 360f / count * i + phaseOffset * 57f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * (Vector3.forward * radius);
                SpawnSpike(center + offset);
            }
        }

        private void SpawnSpike(Vector3 position)
        {
            var spike = TrapSpike.Create(transform, position, Random.value);
            spikes.Add(spike.gameObject);
        }
    }
}
