using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 房间几何构建：地板、带门洞的墙、门。全部程序生成，不依赖预制体。
    /// </summary>
    public static class RoomBuilder
    {
        public const float RoomHalf = 11f;      // 内部半边长（房间 22x22）
        public const float WallThickness = 1f;
        public const float WallHeight = 3f;
        public const float DoorWidth = 4.5f;
        public const float RoomSpacing = 30f;   // 网格间距（留出房间间空隙）

        private static readonly Color FloorColor = new Color(0.33f, 0.34f, 0.38f);
        private static readonly Color WallColor = new Color(0.17f, 0.18f, 0.22f);
        private static readonly Color StartFloorColor = new Color(0.26f, 0.36f, 0.33f);
        private static readonly Color BossFloorColor = new Color(0.38f, 0.20f, 0.22f);
        private static readonly Color TreasureFloorColor = new Color(0.40f, 0.35f, 0.18f);
        private static readonly Color ShopFloorColor = new Color(0.23f, 0.30f, 0.40f);
        private static readonly Color TrapFloorColor = new Color(0.37f, 0.26f, 0.19f);
        private static readonly Color AltarFloorColor = new Color(0.29f, 0.22f, 0.38f);
        private static readonly Color CurseFloorColor = new Color(0.31f, 0.17f, 0.34f);

        public static Vector3 GridToWorld(Vector2Int grid) =>
            new Vector3(grid.x * RoomSpacing, 0f, grid.y * RoomSpacing);

        public static Vector3 DoorLocalOffset(CardinalDir dir) => dir switch
        {
            CardinalDir.North => new Vector3(0, 0, RoomHalf + WallThickness * 0.5f),
            CardinalDir.South => new Vector3(0, 0, -(RoomHalf + WallThickness * 0.5f)),
            CardinalDir.East => new Vector3(RoomHalf + WallThickness * 0.5f, 0, 0),
            _ => new Vector3(-(RoomHalf + WallThickness * 0.5f), 0, 0)
        };

        public static void Build(Transform root, RoomType type, System.Func<CardinalDir, bool> hasDoor)
        {
            Color floorTint = type switch
            {
                RoomType.Start => StartFloorColor,
                RoomType.Boss => BossFloorColor,
                RoomType.Treasure => TreasureFloorColor,
                RoomType.Shop => ShopFloorColor,
                RoomType.Trap => TrapFloorColor,
                RoomType.Altar => AltarFloorColor,
                RoomType.Curse => CurseFloorColor,
                _ => FloorColor
            };

            // 地板
            var floor = VisualFactory.CreatePrimitive(PrimitiveType.Cube, floorTint, root,
                new Vector3(0, -0.5f, 0), new Vector3(RoomHalf * 2f, 1f, RoomHalf * 2f));
            floor.name = "Floor";

            // 棋盘格装饰（空格感）
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if ((x + z) % 2 != 0) continue;
                    var tile = VisualFactory.CreatePrimitive(PrimitiveType.Cube,
                        floorTint * 1.18f, root,
                        new Vector3(x * 7f, 0.01f, z * 7f),
                        new Vector3(6f, 0.05f, 6f));
                    tile.name = "Tile";
                    Object.Destroy(tile.GetComponent<Collider>());
                }
            }

            // 四面墙（有门则留洞）
            BuildWall(root, CardinalDir.North, hasDoor(CardinalDir.North));
            BuildWall(root, CardinalDir.South, hasDoor(CardinalDir.South));
            BuildWall(root, CardinalDir.East, hasDoor(CardinalDir.East));
            BuildWall(root, CardinalDir.West, hasDoor(CardinalDir.West));
        }

        private static void BuildWall(Transform root, CardinalDir dir, bool withDoorGap)
        {
            bool vertical = dir == CardinalDir.North || dir == CardinalDir.South;
            float fixedCoord = (dir == CardinalDir.North || dir == CardinalDir.East) ? 1f : -1f;
            float half = RoomHalf + WallThickness * 0.5f;

            Vector3 basePos = vertical
                ? new Vector3(0, WallHeight * 0.5f, half * fixedCoord)
                : new Vector3(half * fixedCoord, WallHeight * 0.5f, 0);

            Vector3 fullScale = vertical
                ? new Vector3((RoomHalf + WallThickness) * 2f, WallHeight, WallThickness)
                : new Vector3(WallThickness, WallHeight, (RoomHalf + WallThickness) * 2f);

            if (!withDoorGap)
            {
                MakeWallPiece(root, basePos, fullScale);
                return;
            }

            // 留出门洞：左右两段
            float segmentLength = (RoomHalf + WallThickness) - DoorWidth * 0.5f;
            float segmentCenter = DoorWidth * 0.5f + segmentLength * 0.5f;

            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 pos = basePos;
                Vector3 scale = fullScale;
                if (vertical)
                {
                    pos.x = segmentCenter * s;
                    scale.x = segmentLength;
                }
                else
                {
                    pos.z = segmentCenter * s;
                    scale.z = segmentLength;
                }
                MakeWallPiece(root, pos, scale);
            }

            // 门楣
            Vector3 lintelPos = basePos + Vector3.up * (WallHeight * 0.5f - 0.35f);
            Vector3 lintelScale = vertical
                ? new Vector3(DoorWidth, 0.7f, WallThickness)
                : new Vector3(WallThickness, 0.7f, DoorWidth);
            if (!vertical) lintelPos = basePos + Vector3.up * (WallHeight * 0.5f - 0.35f);
            MakeWallPiece(root, lintelPos, lintelScale);
        }

        private static void MakeWallPiece(Transform root, Vector3 pos, Vector3 scale)
        {
            var wall = VisualFactory.CreatePrimitive(PrimitiveType.Cube, WallColor, root, pos, scale);
            wall.name = "Wall";
            wall.AddComponent<WallTag>();
            wall.layer = 0;
        }
    }
}
