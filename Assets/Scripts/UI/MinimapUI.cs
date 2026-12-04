using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoguelikeGame.Core
{
    /// <summary>小地图：仅显示已发现的房间。</summary>
    public class MinimapUI : MonoBehaviour
    {
        public static MinimapUI Instance { get; private set; }

        private const float Cell = 17f;
        private Transform gridRoot;
        private readonly List<GameObject> cells = new List<GameObject>();

        public static MinimapUI Create(Transform parent)
        {
            var root = new GameObject("Minimap");
            root.transform.SetParent(parent, false);

            var rt = root.AddComponent<RectTransform>();
            UIFactory.Anchor(rt, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -120f), new Vector2(Cell * 11f + 16f, Cell * 11f + 16f));

            var card = root.AddComponent<Image>();
            card.sprite = UIFactory.Rounded;
            card.type = Image.Type.Sliced;
            card.color = new Color(0.30f, 0.30f, 0.36f, 0.9f);
            card.raycastTarget = false;

            var bgGo = new GameObject("Inner");
            bgGo.transform.SetParent(root.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(2f, 2f);
            bgRt.offsetMax = new Vector2(-2f, -2f);
            var bg = bgGo.AddComponent<Image>();
            bg.sprite = UIFactory.Rounded;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.05f, 0.05f, 0.07f, 0.72f);
            bg.raycastTarget = false;

            var minimap = root.AddComponent<MinimapUI>();
            var grid = new GameObject("Grid").AddComponent<RectTransform>();
            grid.transform.SetParent(root.transform, false);
            grid.anchorMin = Vector2.zero;
            grid.anchorMax = Vector2.one;
            grid.offsetMin = Vector2.zero;
            grid.offsetMax = Vector2.zero;
            minimap.gridRoot = grid.transform;

            Instance = minimap;
            return minimap;
        }

        public void Refresh()
        {
            ClearCells();

            var dungeon = DungeonManager.Instance;
            if (dungeon == null || GameManager.Instance == null) return;

            // 已探索房间：显示真实房型；与已探索房间相邻的：只提示「这里有房」，不给房型。
            var visited = new HashSet<Vector2Int>();
            foreach (var kv in dungeon.Rooms)
            {
                if (kv.Value != null && kv.Value.WasVisited) visited.Add(kv.Key);
            }

            foreach (var kv in dungeon.Rooms)
            {
                var room = kv.Value;
                if (room == null) continue;

                bool isVisited = room.WasVisited;
                bool isFrontier = !isVisited && IsAdjacent(kv.Key, visited);
                if (!isVisited && !isFrontier) continue;      // 迷雾：未探索且不相邻，不画

                Color color;
                Vector2 size;

                if (isVisited)
                {
                    color = RoomColor(room.Type);
                    if (room == dungeon.CurrentRoom) color = Color.white;
                    size = new Vector2(Cell - 2f, Cell - 2f);
                }
                else
                {
                    // 相邻但没进去过：暗灰小块，只表示「连通」
                    color = new Color(0.46f, 0.48f, 0.55f, 0.55f);
                    size = new Vector2(Cell - 7f, Cell - 7f);
                }

                var cell = UIFactory.CreateImage(gridRoot, color, size, true);
                var crt = cell.rectTransform;
                crt.anchorMin = new Vector2(0f, 1f);
                crt.anchorMax = new Vector2(0f, 1f);
                crt.pivot = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(
                    12f + (kv.Key.x + DungeonGenerator.GridRadius + 0.5f) * Cell,
                    -12f - (kv.Key.y + DungeonGenerator.GridRadius + 0.5f) * Cell);

                cells.Add(cell.gameObject);
            }
        }

        /// <summary>四邻里有任意一间已探索，就算「前方有路」。</summary>
        private static bool IsAdjacent(Vector2Int pos, HashSet<Vector2Int> visited)
        {
            return visited.Contains(pos + Vector2Int.up)
                || visited.Contains(pos + Vector2Int.down)
                || visited.Contains(pos + Vector2Int.left)
                || visited.Contains(pos + Vector2Int.right);
        }

        private static Color RoomColor(RoomType type)
        {
            switch (type)
            {
                case RoomType.Boss: return new Color(0.9f, 0.3f, 0.3f);
                case RoomType.Treasure: return new Color(0.95f, 0.8f, 0.3f);
                case RoomType.Shop: return new Color(0.4f, 0.7f, 1f);
                case RoomType.Start: return new Color(0.5f, 0.9f, 0.5f);
                case RoomType.Trap: return new Color(0.95f, 0.6f, 0.3f);
                case RoomType.Altar: return new Color(0.7f, 0.5f, 1f);
                case RoomType.Curse: return new Color(0.75f, 0.3f, 0.85f);
                case RoomType.Gamble: return new Color(0.98f, 0.78f, 0.28f);
                case RoomType.Trial: return new Color(0.35f, 0.85f, 0.8f);
                default: return new Color(0.75f, 0.75f, 0.8f);
            }
        }

        private void ClearCells()
        {
            foreach (var c in cells)
            {
                if (c != null) Destroy(c);
            }
            cells.Clear();
        }
    }
}
