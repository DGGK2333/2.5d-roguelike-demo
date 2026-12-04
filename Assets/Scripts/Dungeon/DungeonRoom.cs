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

            Music.SetBoss(Type == RoomType.Boss);
            AnnounceRoom();

            LockDoors(true);

            if (!IsCleared) PopulateRoom();
            else UnlockIfClear();
        }

        public void ExitRoom()
        {
            IsActive = false;
        }

        /// <summary>进门时报一下房型与规则，避免玩家不知道进了什么房。</summary>
        private void AnnounceRoom()
        {
            if (IsCleared) return;

            switch (Type)
            {
                case RoomType.Treasure:
                    Toast.Show("宝箱房：拿走宝物才能开门", new Color(1f, 0.85f, 0.4f));
                    break;
                case RoomType.Shop:
                    Toast.Show("商店：F 键花金币购买", new Color(1f, 0.9f, 0.55f));
                    break;
                case RoomType.Trap:
                    Toast.Show("陷阱房：躲开地刺，拿走中央宝物才开门", new Color(1f, 0.6f, 0.45f));
                    break;
                case RoomType.Altar:
                    Toast.Show("祭坛：F 键献祭生命换高稀有度道具", new Color(0.8f, 0.6f, 1f));
                    break;
                case RoomType.Curse:
                    Toast.Show("诅咒房：好货自带诅咒，拿光才开门", new Color(0.8f, 0.45f, 1f));
                    break;
                case RoomType.Gamble:
                    Toast.Show("赌徒房：F 键押 15 金币赌一把", new Color(1f, 0.82f, 0.45f));
                    break;
                case RoomType.Trial:
                    Toast.Show("限时讨伐：40 秒内清空敌人", new Color(0.55f, 0.95f, 0.9f));
                    break;
            }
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
                case RoomType.Gamble:
                    GambleRoom.Build(this);
                    IsCleared = true;
                    UnlockIfClear();
                    break;
                case RoomType.Trial:
                    TrialRoom.Build(this);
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

            int floor = GameManager.Instance != null ? GameManager.Instance.Stats.Floor : 1;
            float spread = HalfExtent - 3f;
            float safeRadius = HalfExtent - 2.5f;

            var player = GameObject.FindGameObjectWithTag("Player");
            Vector3 playerPos = player != null ? player.transform.position : Center + Vector3.forward * 999f;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = Center;

                // 不要刷在玩家脚底（传送进房/开门瞬间被包夹），同时保证在房间内
                for (int attempt = 0; attempt < 14; attempt++)
                {
                    Vector2 circle = Random.insideUnitCircle * spread;
                    Vector3 candidate = Center + new Vector3(circle.x, 0f, circle.y);
                    candidate.x = Mathf.Clamp(candidate.x, Center.x - safeRadius, Center.x + safeRadius);
                    candidate.z = Mathf.Clamp(candidate.z, Center.z - safeRadius, Center.z + safeRadius);
                    pos = candidate;
                    if ((pos - playerPos).magnitude >= 4.5f) break;
                }

                var data = GameDatabase.PickWeighted(pool);
                if (data == null) continue;

                var enemy = SpawnEnemy(data, pos);
                if (enemy != null && GameDatabase.RollElite(floor)) enemy.MarkElite();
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
            int floor = GameManager.Instance != null ? GameManager.Instance.Stats.Floor : 1;
            bool final = GameManager.Instance != null && GameManager.Instance.IsFinalFloor;

            var bossData = GameDatabase.CreateBossData(floor);
            if (final) bossData.enemyName = "终焉守卫";

            SpawnEnemy(bossData, Center + new Vector3(0, 0, 4f));

            if (final) Toast.Show("终焉守卫降临 —— 击破它就能通关", new Color(1f, 0.5f, 0.42f));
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
            LockDoors(false);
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
