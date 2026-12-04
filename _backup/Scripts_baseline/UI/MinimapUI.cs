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

            foreach (var kv in dungeon.Rooms)
            {
                var room = kv.Value;
                if (room == null || !room.WasVisited) continue;

                Color color = room.Type switch
                {
                    RoomType.Boss => new Color(0.9f, 0.3f, 0.3f),
                    RoomType.Treasure => new Color(0.95f, 0.8f, 0.3f),
                    RoomType.Shop => new Color(0.4f, 0.7f, 1f),
                    RoomType.Start => new Color(0.5f, 0.9f, 0.5f),
                    RoomType.Trap => new Color(0.95f, 0.6f, 0.3f),
                    RoomType.Altar => new Color(0.7f, 0.5f, 1f),
                    RoomType.Curse => new Color(0.75f, 0.3f, 0.85f),
                    RoomType.Gamble => new Color(0.98f, 0.78f, 0.28f),
                    RoomType.Trial => new Color(0.35f, 0.85f, 0.8f),
                    _ => new Color(0.75f, 0.75f, 0.8f)
                };

                if (room == dungeon.CurrentRoom) color = Color.white;

                var cell = UIFactory.CreateImage(gridRoot, color, new Vector2(Cell - 2f, Cell - 2f), true);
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
