using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>地牢运行时管理：实例化房间、传送玩家、维护当前房间。</summary>
    public class DungeonManager : MonoBehaviour
    {
        public static DungeonManager Instance { get; private set; }

        public DungeonRoom CurrentRoom { get; private set; }
        public IReadOnlyDictionary<Vector2Int, DungeonRoom> Rooms => rooms;

        private readonly Dictionary<Vector2Int, DungeonRoom> rooms = new Dictionary<Vector2Int, DungeonRoom>();
        private Transform root;
        private Transform player;
        private int nextSeed;

        private void Awake()
        {
            Instance = this;
        }

        public void Initialize(Transform playerTransform, int seed)
        {
            player = playerTransform;
            nextSeed = seed;
        }

        public void Build(int floor)
        {
            Clear();

            root = new GameObject($"Dungeon_Floor{floor}").transform;
            var layout = DungeonGenerator.Generate(floor, nextSeed + floor * 7919);

            // 先创建全部房间
            foreach (var kv in layout)
            {
                var go = new GameObject("Room");
                go.transform.SetParent(root, false);
                go.transform.position = RoomBuilder.GridToWorld(kv.Key);

                var room = go.AddComponent<DungeonRoom>();
                var data = BuildRoomData(kv.Value);
                room.Setup(kv.Key, kv.Value, data);
                RoomBuilder.Build(go.transform, kv.Value, dir => layout.ContainsKey(DungeonGenerator.Offset(kv.Key, dir)),
                    floor, (kv.Key.x * 73856093) ^ (kv.Key.y * 19349663) ^ (floor * 83492791));
                rooms[kv.Key] = room;
            }

            // 再连接门
            foreach (var kv in layout)
            {
                var room = rooms[kv.Key];
                foreach (CardinalDir dir in System.Enum.GetValues(typeof(CardinalDir)))
                {
                    var neighbourGrid = DungeonGenerator.Offset(kv.Key, dir);
                    if (!rooms.ContainsKey(neighbourGrid)) continue;
                    room.AddDoor(Door.Create(room.transform, dir, neighbourGrid));
                }
            }

            // 玩家放到起始房
            var startRoom = rooms[Vector2Int.zero];
            PlacePlayer(startRoom, Vector3.zero);
            startRoom.EnterRoom();
        }

        private RoomData BuildRoomData(RoomType type)
        {
            var data = ScriptableObject.CreateInstance<RoomData>();
            data.roomType = type;

            int floor = GameManager.Instance != null ? GameManager.Instance.Stats.Floor : 1;
            switch (type)
            {
                case RoomType.Start:
                    data.minEnemies = 0;
                    data.maxEnemies = 0;
                    break;
                case RoomType.Boss:
                    data.minEnemies = 0;
                    data.maxEnemies = 0;
                    break;
                case RoomType.Trap:
                case RoomType.Altar:
                case RoomType.Curse:
                case RoomType.Gamble:
                case RoomType.Trial:
                    data.minEnemies = 0;
                    data.maxEnemies = 0;
                    break;
                case RoomType.Normal:
                    data.minEnemies = Mathf.Min(8, 3 + floor);
                    data.maxEnemies = Mathf.Min(11, 5 + floor * 2);
                    data.enemySpawns = GameDatabase.DefaultEnemyPool();
                    break;
                default:
                    data.minEnemies = 0;
                    data.maxEnemies = 0;
                    break;
            }
            return data;
        }

        private void PlacePlayer(DungeonRoom room, Vector3 position)
        {
            if (player == null) return;

            var rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.position = position;
            }
            player.position = position;

            var cam = Camera.main;
            if (cam != null)
            {
                var follower = cam.GetComponent<CameraFollower>();
                if (follower != null) follower.SnapTo();
            }
        }

        /// <summary>穿过门，移动到相邻房。</summary>
        public void Travel(Door door)
        {
            if (CurrentRoom == null) return;

            var targetGrid = door.TargetGrid;
            if (!rooms.TryGetValue(targetGrid, out var targetRoom)) return;

            var fromRoom = CurrentRoom;
            var entryDir = DungeonGenerator.Opposite(door.Dir);
            Vector3 entry = targetRoom.DoorWorldPos(entryDir);
            Vector3 inward = (targetRoom.Center - entry).normalized * 2.4f;
            Vector3 spawn = entry + inward;

            ScreenFade.Transition(() =>
            {
                if (fromRoom != null) fromRoom.ExitRoom();
                CurrentRoom = null;

                PlacePlayer(targetRoom, spawn);
                targetRoom.EnterRoom();
            });
        }

        public void OnRoomEntered(DungeonRoom room)
        {
            CurrentRoom = room;
            GameManager.Instance?.Stats.RecordRoomDiscovered();
            MinimapUI.Instance?.Refresh();
        }

        public DungeonRoom GetRoom(Vector2Int grid)
        {
            rooms.TryGetValue(grid, out var r);
            return r;
        }

        /// <summary>直接传送到指定房间（调试 / 传送道具用）。</summary>
        public bool TeleportTo(Vector2Int grid)
        {
            if (!rooms.TryGetValue(grid, out var room)) return false;

            CurrentRoom?.ExitRoom();
            CurrentRoom = null;
            PlacePlayer(room, room.Center);
            room.EnterRoom();
            return true;
        }

        public void Clear()
        {
            foreach (var room in rooms.Values)
            {
                if (room != null) Destroy(room.gameObject);
            }
            rooms.Clear();
            CurrentRoom = null;
        }
    }
}
