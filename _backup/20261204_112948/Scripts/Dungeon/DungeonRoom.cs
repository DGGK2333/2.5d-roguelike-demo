using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    public enum CardinalDir { North, South, East, West }

    /// <summary>
    /// 单个地牢房间。负责锁定/解锁、刷怪、清理判定与边界。
    /// </summary>
    public class DungeonRoom : MonoBehaviour
    {
        public Vector2Int GridPos { get; private set; }
        public RoomType Type { get; private set; }
        public RoomData Data { get; private set; }
        public bool IsCleared { get; private set; }
        public bool IsActive { get; private set; }
        public bool WasVisited { get; private set; }

        public float HalfExtent = RoomBuilder.RoomHalf;
        public Vector3 Center => transform.position;

        private readonly Dictionary<CardinalDir, Door> doors = new Dictionary<CardinalDir, Door>();
        private readonly List<EnemyBase> enemies = new List<EnemyBase>();
        private readonly List<GameObject> props = new List<GameObject>();
        private GameObject contentRoot;

        public IEnumerable<Door> Doors => doors.Values;
        public int LivingEnemies => enemies.Count;

        public void Setup(Vector2Int gridPos, RoomType type, RoomData data)
        {
            GridPos = gridPos;
            Type = type;
            Data = data;
            name = $"Room_{gridPos.x}_{gridPos.y}_{type}";
            contentRoot = new GameObject("Content");
            contentRoot.transform.SetParent(transform, false);
        }

        public void AddDoor(Door door)
        {
            doors[door.Dir] = door;
        }

        public Door GetDoor(CardinalDir dir)
        {
            doors.TryGetValue(dir, out var d);
            return d;
        }

        public bool HasDoor(CardinalDir dir) => doors.ContainsKey(dir);

        public bool ContainsXZ(Vector3 worldPos, float margin)
        {
            Vector3 local = worldPos - Center;
            return Mathf.Abs(local.x) < HalfExtent - margin && Mathf.Abs(local.z) < HalfExtent - margin;
        }

        public Vector3 DoorWorldPos(CardinalDir dir)
        {
            Vector3 offset = dir switch
            {
                CardinalDir.North => new Vector3(0, 0, HalfExtent),
                CardinalDir.South => new Vector3(0, 0, -HalfExtent),
                CardinalDir.East => new Vector3(HalfExtent, 0, 0),
                _ => new Vector3(-HalfExtent, 0, 0)
            };
            return Center + offset;
        }

        /// <summary>玩家踏入房间。</summary>
        public void EnterRoom()
        {
            if (IsActive) return;
            IsActive = true;
            WasVisited = true;

            DungeonManager.Instance?.OnRoomEntered(this);
            EventManager.OnRoomEntered.Invoke(name);

            LockDoors(true);

            if (!IsCleared) PopulateRoom();
            else UnlockIfClear();
        }

        public void ExitRoom()
        {
            IsActive = false;
        }

        private void PopulateRoom()
        {
            switch (Type)
            {
                case RoomType.Start:
                    IsCleared = true;
                    UnlockIfClear();
                    break;
                case RoomType.Normal:
                    SpawnEnemies();
                    break;
                case RoomType.Treasure:
                    SpawnTreasure();
                    break;
                case RoomType.Shop:
                    SpawnShop();
                    break;
                case RoomType.Boss:
                    SpawnBoss();
                    break;
                case RoomType.Trap:
                    TrapRoom.Build(this);
                    break;
                case RoomType.Curse:
                    CurseRoom.Build(this);
                    break;
                case RoomType.Altar:
                    Altar.Build(this);
                    IsCleared = true;
                    UnlockIfClear();
                    break;
            }
        }

        private void SpawnEnemies()
        {
            var pool = Data != null && Data.enemySpawns != null && Data.enemySpawns.Length > 0
                ? Data.enemySpawns
                : GameDatabase.DefaultEnemyPool();

            int maxBudget = Data != null ? Data.maxEnemies : 5;
            int minBudget = Data != null ? Data.minEnemies : 3;
            int count = Random.Range(minBudget, maxBudget + 1);

            float spread = HalfExtent - 3f;
            for (int i = 0; i < count; i++)
            {
                Vector2 circle = Random.insideUnitCircle * spread;
                Vector3 pos = Center + new Vector3(circle.x, 0f, circle.y);
                if ((pos - Center).magnitude < 3f) pos += new Vector3(3f, 0f, 0f);

                var data = GameDatabase.PickWeighted(pool);
                if (data != null) SpawnEnemy(data, pos);
            }

            if (enemies.Count == 0) MarkCleared();
        }

        public EnemyBase SpawnEnemy(EnemyData data, Vector3 pos)
        {
            var go = new GameObject(data.enemyName);
            go.transform.SetParent(contentRoot.transform, false);
            go.transform.position = pos;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.mass = 2f;
            rb.drag = 6f;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.9f, 1.15f, 0.9f);
            col.center = new Vector3(0f, 0.05f, 0f);

            EnemyBase enemy = data.archetype switch
            {
                EnemyArchetype.Boss => go.AddComponent<BossEnemy>(),
                EnemyArchetype.Charger => go.AddComponent<ChargerEnemy>(),
                EnemyArchetype.Splitter => go.AddComponent<SplitterEnemy>(),
                _ => go.AddComponent<EnemyBase>()
            };
            enemy.Configure(data, this);
            enemies.Add(enemy);
            return enemy;
        }

        private void SpawnBoss()
        {
            var bossData = GameDatabase.CreateBossData(GameManager.Instance != null ? GameManager.Instance.Stats.Floor : 1);
            SpawnEnemy(bossData, Center + new Vector3(0, 0, 4f));
        }

        private void SpawnTreasure()
        {
            int pedestals_count = Random.Range(1, 3);
            for (int i = 0; i < pedestals_count; i++)
            {
                float angle = (360f / pedestals_count) * i + 90f;
                Vector3 offset = Quaternion.Euler(0, angle, 0) * (Vector3.forward * 4f);
                var p = ItemPedestal.Create(Center + offset, contentRoot.transform);
                RegisterPedestal(p);
            }
            IsCleared = true;
            UnlockIfClear();
        }

        private void SpawnShop()
        {
            var coin = GameManager.Instance != null ? GameManager.Instance.Stats.Coins : 0;
            for (int i = 0; i < 3; i++)
            {
                Vector3 offset = new Vector3((i - 1) * 4.5f, 0, 4f);
                ItemPedestal.Create(Center + offset, contentRoot.transform, true,
                    GameDatabase.ShopPrice(i));
            }
            IsCleared = true;
            UnlockIfClear();
        }

        public void NotifyEnemyDied(EnemyBase enemy)
        {
            enemies.Remove(enemy);
            if (enemies.Count == 0 && !IsCleared) MarkCleared();
        }

        public void MarkCleared()
        {
            if (IsCleared) return;
            IsCleared = true;
            UnlockIfClear();

            GameManager.Instance?.Stats.RecordRoomCleared();
            EventManager.OnRoomCleared.Invoke();
            Sfx.Play(SfxType.Clear, 0.5f);

            if (Type == RoomType.Boss) GameManager.Instance?.OnBossDefeated();
        }

        private void UnlockIfClear()
        {
            if (!IsCleared) return;
            if (IsActive) LockDoors(false);
            else LockDoors(false);
        }

        public void LockDoors(bool locked)
        {
            foreach (var door in doors.Values)
            {
                door.SetLocked(locked);
            }
        }

        public void RegisterProp(GameObject prop) => props.Add(prop);

        // ---------- 基座（陷阱房/诅咒房的清房条件） ----------

        private readonly List<ItemPedestal> roomPedestals = new List<ItemPedestal>();

        public void RegisterPedestal(ItemPedestal pedestal)
        {
            if (pedestal == null) return;
            pedestal.Owner = this;
            roomPedestals.Add(pedestal);
        }

        public void NotifyPedestalTaken(ItemPedestal pedestal)
        {
            roomPedestals.Remove(pedestal);

            if (roomPedestals.Count == 0 && !IsCleared &&
                (Type == RoomType.Trap || Type == RoomType.Curse))
            {
                MarkCleared();
            }
        }
    }
}
