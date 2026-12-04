using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>地牢布局生成（纯数据，无副作用）。</summary>
    public static class DungeonGenerator
    {
        public const int GridRadius = 5;
        public const int MaxRooms = 15;

        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 0), new Vector2Int(-1, 0)
        };

        /// <summary>生成房间图：键为网格坐标，值为房间类型。</summary>
        public static Dictionary<Vector2Int, RoomType> Generate(int floor, int seed)
        {
            var rng = new System.Random(seed);
            var layout = new Dictionary<Vector2Int, RoomType>();
            var start = Vector2Int.zero;
            layout[start] = RoomType.Start;

            // 1. 随机游走铺出主路径到 Boss 房
            Vector2Int boss = PickBossPosition(rng);
            Vector2Int current = start;
            var path = new List<Vector2Int> { start };

            int guard = 0;
            while (current != boss && guard++ < 200)
            {
                Vector2Int step = StepToward(current, boss, rng);
                current += step;

                if (layout.ContainsKey(current)) continue;
                layout[current] = RoomType.Normal;
                path.Add(current);
            }
            layout[boss] = RoomType.Boss;

            // 2. 死胡同分支：宝箱 / 商店 / 陷阱 / 祭坛 / 诅咒，每种最多一个
            var placed = new HashSet<RoomType>();
            var candidates = new List<Vector2Int>();

            foreach (var room in new List<Vector2Int>(layout.Keys))
            {
                if (layout.Count >= MaxRooms) break;
                if (room == boss || room == start) continue;
                if (rng.NextDouble() > 0.55) continue;

                var free = FreeNeighbours(room, layout, rng);
                if (free.Count == 0) continue;

                var branch = free[rng.Next(free.Count)];
                layout[branch] = PickBranchType(rng, placed);
                candidates.Add(branch);
            }

            // 3. 保底：本层至少两种特殊房间
            foreach (var room in new List<Vector2Int>(layout.Keys))
            {
                if (placed.Count >= 2) break;
                if (layout.Count >= MaxRooms) break;
                if (room == boss || room == start) continue;

                var free = FreeNeighbours(room, layout, rng);
                if (free.Count == 0) continue;

                var type = PickBranchType(rng, placed);
                if (type == RoomType.Normal) continue;
                layout[free[0]] = type;
            }

            // 4. 保底：每层至少一个「事件房」（陷阱 / 祭坛 / 诅咒），保证玩法展示得出来
            bool hasEventRoom = placed.Contains(RoomType.Trap)
                                || placed.Contains(RoomType.Altar)
                                || placed.Contains(RoomType.Curse)
                                || placed.Contains(RoomType.Gamble)
                                || placed.Contains(RoomType.Trial);

            if (!hasEventRoom)
            {
                var eventTypes = new[]
                {
                    RoomType.Trap, RoomType.Altar, RoomType.Curse, RoomType.Gamble, RoomType.Trial
                };
                foreach (var room in new List<Vector2Int>(layout.Keys))
                {
                    if (room == boss || room == start) continue;
                    if (layout.Count >= MaxRooms) break;

                    var free = FreeNeighbours(room, layout, rng);
                    if (free.Count == 0) continue;

                    layout[free[0]] = eventTypes[rng.Next(eventTypes.Length)];
                    break;
                }
            }

            // 5. 成环：在同时贴着两个已有房间的空位再塞一间普通房，形成回环，避免纯树状一条线
            int loopTries = 0;
            while (loopTries++ < 14 && layout.Count < MaxRooms)
            {
                var keys = new List<Vector2Int>(layout.Keys);
                var anchorRoom = keys[rng.Next(keys.Count)];

                var free = FreeNeighbours(anchorRoom, layout, rng);
                bool placedLoop = false;

                foreach (var candidate in free)
                {
                    int adjacent = 0;
                    foreach (var d in Dirs)
                    {
                        if (layout.ContainsKey(candidate + d)) adjacent++;
                    }

                    if (adjacent < 2) continue;
                    layout[candidate] = RoomType.Normal;
                    placedLoop = true;
                    break;
                }

                if (!placedLoop) continue;
            }

            return layout;
        }

        private static RoomType PickBranchType(System.Random rng, HashSet<RoomType> placed)
        {
            // 权重表；已放置的特殊房权重归零
            var table = new List<(RoomType type, int weight)>
            {
                (RoomType.Normal, 30),
                (RoomType.Treasure, placed.Contains(RoomType.Treasure) ? 0 : 22),
                (RoomType.Shop, placed.Contains(RoomType.Shop) ? 0 : 18),
                (RoomType.Trap, placed.Contains(RoomType.Trap) ? 0 : 16),
                (RoomType.Altar, placed.Contains(RoomType.Altar) ? 0 : 12),
                (RoomType.Curse, placed.Contains(RoomType.Curse) ? 0 : 14),
                (RoomType.Gamble, placed.Contains(RoomType.Gamble) ? 0 : 11),
                (RoomType.Trial, placed.Contains(RoomType.Trial) ? 0 : 13)
            };

            int total = 0;
            foreach (var e in table) total += e.weight;
            if (total <= 0) return RoomType.Normal;

            int roll = rng.Next(total);
            int acc = 0;
            foreach (var e in table)
            {
                acc += e.weight;
                if (roll < acc)
                {
                    if (e.type != RoomType.Normal) placed.Add(e.type);
                    return e.type;
                }
            }
            return RoomType.Normal;
        }

        private static Vector2Int PickBossPosition(System.Random rng)
        {
            var dir = Dirs[rng.Next(Dirs.Length)];
            var perp = new Vector2Int(dir.y, dir.x);
            int distance = 4 + rng.Next(2);
            int lateral = rng.Next(3) - 1;
            return dir * distance + perp * lateral;
        }

        private static Vector2Int StepToward(Vector2Int from, Vector2Int to, System.Random rng)
        {
            Vector2Int delta = to - from;

            // 25% 概率走垂直方向制造弯路
            if (rng.NextDouble() < 0.25)
            {
                var options = new List<Vector2Int>();
                foreach (var d in Dirs)
                {
                    var candidate = from + d;
                    if (Vector2Int.Distance(candidate, to) < Vector2Int.Distance(from, to) + 1.5f)
                        options.Add(d);
                }
                if (options.Count > 0) return options[rng.Next(options.Count)];
            }

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                return new Vector2Int(System.Math.Sign(delta.x), 0);
            if (delta.y != 0)
                return new Vector2Int(0, System.Math.Sign(delta.y));

            return new Vector2Int(System.Math.Sign(delta.x), 0);
        }

        private static List<Vector2Int> FreeNeighbours(Vector2Int room,
            Dictionary<Vector2Int, RoomType> layout, System.Random rng)
        {
            var result = new List<Vector2Int>();
            foreach (var d in Dirs)
            {
                var candidate = room + d;
                if (Mathf.Abs(candidate.x) > GridRadius || Mathf.Abs(candidate.y) > GridRadius) continue;
                if (layout.ContainsKey(candidate)) continue;

                // 避免相邻过多造成密集粘连
                int adjacent = 0;
                foreach (var dd in Dirs)
                {
                    if (layout.ContainsKey(candidate + dd)) adjacent++;
                }
                if (adjacent >= 3) continue;

                result.Add(candidate);
            }
            return result;
        }

        public static CardinalDir DirBetween(Vector2Int from, Vector2Int to)
        {
            if (to.y > from.y) return CardinalDir.North;
            if (to.y < from.y) return CardinalDir.South;
            if (to.x > from.x) return CardinalDir.East;
            return CardinalDir.West;
        }

        public static CardinalDir Opposite(CardinalDir dir) => dir switch
        {
            CardinalDir.North => CardinalDir.South,
            CardinalDir.South => CardinalDir.North,
            CardinalDir.East => CardinalDir.West,
            _ => CardinalDir.East
        };

        public static Vector2Int Offset(Vector2Int grid, CardinalDir dir) => dir switch
        {
            CardinalDir.North => grid + new Vector2Int(0, 1),
            CardinalDir.South => grid + new Vector2Int(0, -1),
            CardinalDir.East => grid + new Vector2Int(1, 0),
            _ => grid + new Vector2Int(-1, 0)
        };
    }
}
