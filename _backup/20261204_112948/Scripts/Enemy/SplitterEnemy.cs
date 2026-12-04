using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>分裂体：死亡时裂成两只小虫。</summary>
    public class SplitterEnemy : EnemyBase
    {
        private static EnemyData spawnData;
        private bool split;

        private static EnemyData SpawnData
        {
            get
            {
                if (spawnData == null)
                {
                    spawnData = GameDatabase.MakeEnemy("裂片", 10f, 3.2f, 6f,
                        EnemyBehaviorType.Chase, 14f, 1.3f, 0.7f, new Color(0.9f, 0.55f, 0.75f));
                    spawnData.minCoins = 0;
                    spawnData.maxCoins = 1;
                }
                return spawnData;
            }
        }

        protected override void Die()
        {
            if (isDead) return;

            if (!split && room != null)
            {
                split = true;
                for (int i = 0; i < 2; i++)
                {
                    float angle = i == 0 ? -50f : 50f;
                    Vector3 offset = Quaternion.Euler(0f, angle, 0f) * transform.forward * 1.3f;
                    room.SpawnEnemy(SpawnData, transform.position + offset);
                }
            }

            base.Die();
        }
    }
}
