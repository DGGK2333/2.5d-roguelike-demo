using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>每层的地牢主题：底色、墙色、点缀色与装饰密度。</summary>
    public struct FloorTheme
    {
        public Color floor;
        public Color wall;
        public Color accent;
        public float rubble;
        public bool braziers;
        public string label;

        public static FloorTheme For(int floor)
        {
            switch (((floor - 1) % 6 + 6) % 6)
            {
                case 0:
                    return new FloorTheme
                    {
                        floor = new Color(0.31f, 0.32f, 0.37f),
                        wall = new Color(0.16f, 0.17f, 0.21f),
                        accent = new Color(0.42f, 0.45f, 0.55f),
                        rubble = 0.30f, braziers = true, label = "浅露石厅"
                    };
                case 1:
                    return new FloorTheme
                    {
                        floor = new Color(0.26f, 0.33f, 0.28f),
                        wall = new Color(0.14f, 0.19f, 0.15f),
                        accent = new Color(0.36f, 0.55f, 0.38f),
                        rubble = 0.55f, braziers = false, label = "苔穴"
                    };
                case 2:
                    return new FloorTheme
                    {
                        floor = new Color(0.35f, 0.25f, 0.21f),
                        wall = new Color(0.20f, 0.13f, 0.11f),
                        accent = new Color(0.78f, 0.42f, 0.22f),
                        rubble = 0.70f, braziers = true, label = "熔渣坑道"
                    };
                case 3:
                    return new FloorTheme
                    {
                        floor = new Color(0.28f, 0.34f, 0.40f),
                        wall = new Color(0.15f, 0.20f, 0.26f),
                        accent = new Color(0.52f, 0.78f, 0.92f),
                        rubble = 0.35f, braziers = true, label = "冰窖"
                    };
                case 4:
                    return new FloorTheme
                    {
                        floor = new Color(0.24f, 0.20f, 0.31f),
                        wall = new Color(0.13f, 0.10f, 0.19f),
                        accent = new Color(0.60f, 0.38f, 0.88f),
                        rubble = 0.45f, braziers = true, label = "深渊回廊"
                    };
                default:
                    return new FloorTheme
                    {
                        floor = new Color(0.33f, 0.22f, 0.22f),
                        wall = new Color(0.19f, 0.11f, 0.11f),
                        accent = new Color(0.92f, 0.68f, 0.30f),
                        rubble = 0.40f, braziers = true, label = "终焉神殿"
                    };
            }
        }
    }

    /// <summary>
    /// 房间几何构建：地板、带门洞的墙、门、立柱、碎石、壁灯。全部程序生成，不依赖预制体。
    /// </summary>
    public static class RoomBuilder
    {
        public const float RoomHalf = 11f;      // 内部半边长（房间 22x22）
        public const float WallThickness = 1f;
        public const float WallHeight = 3f;
        public const float DoorWidth = 4.5f;
        public const float RoomSpacing = 30f;   // 网格间距（留出房间间空隙）

        private static readonly Color StartFloorColor = new Color(0.26f, 0.36f, 0.33f);
        private static readonly Color BossFloorColor = new Color(0.38f, 0.20f, 0.22f);
        private static readonly Color TreasureFloorColor = new Color(0.40f, 0.35f, 0.18f);
        private static readonly Color ShopFloorColor = new Color(0.23f, 0.30f, 0.40f);
        private static readonly Color TrapFloorColor = new Color(0.37f, 0.26f, 0.19f);
        private static readonly Color AltarFloorColor = new Color(0.29f, 0.22f, 0.38f);
        private static readonly Color CurseFloorColor = new Color(0.31f, 0.17f, 0.34f);
        private static readonly Color GambleFloorColor = new Color(0.42f, 0.32f, 0.14f);
        private static readonly Color TrialFloorColor = new Color(0.19f, 0.35f, 0.36f);

        public static Vector3 GridToWorld(Vector2Int grid) =>
            new Vector3(grid.x * RoomSpacing, 0f, grid.y * RoomSpacing);

        public static Vector3 DoorLocalOffset(CardinalDir dir) => dir switch
        {
            CardinalDir.North => new Vector3(0, 0, RoomHalf + WallThickness * 0.5f),
            CardinalDir.South => new Vector3(0, 0, -(RoomHalf + WallThickness * 0.5f)),
            CardinalDir.East => new Vector3(RoomHalf + WallThickness * 0.5f, 0, 0),
            _ => new Vector3(-(RoomHalf + WallThickness * 0.5f), 0, 0)
        };

        public static void Build(Transform root, RoomType type, System.Func<CardinalDir, bool> hasDoor,
            int floor = 1, int decorSeed = 0)
        {
            var theme = FloorTheme.For(floor);

            Color floorTint = Color.Lerp(theme.floor, TypeTint(type), type == RoomType.Normal ? 0.25f : 0.55f);
            Color wallTint = Color.Lerp(theme.wall, floorTint, 0.22f);

            // 地板
            var floorGo = VisualFactory.CreatePrimitive(PrimitiveType.Cube, floorTint, root,
                new Vector3(0, -0.5f, 0), new Vector3(RoomHalf * 2f, 1f, RoomHalf * 2f));
            floorGo.name = "Floor";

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

            // 内嵌边框：把可走区域和墙根分开
            BuildInlay(root, theme.accent);

            var rng = new System.Random(decorSeed != 0 ? decorSeed : root.GetInstanceID());

            // 四面墙（有门则留洞）
            BuildWall(root, CardinalDir.North, hasDoor(CardinalDir.North), wallTint);
            BuildWall(root, CardinalDir.South, hasDoor(CardinalDir.South), wallTint);
            BuildWall(root, CardinalDir.East, hasDoor(CardinalDir.East), wallTint);
            BuildWall(root, CardinalDir.West, hasDoor(CardinalDir.West), wallTint);

            BuildPillars(root, theme, rng);
            BuildRubble(root, theme, rng);
            if (theme.braziers) BuildBraziers(root, theme, rng);
        }

        private static Color TypeTint(RoomType type) => type switch
        {
            RoomType.Start => StartFloorColor,
            RoomType.Boss => BossFloorColor,
            RoomType.Treasure => TreasureFloorColor,
            RoomType.Shop => ShopFloorColor,
            RoomType.Trap => TrapFloorColor,
            RoomType.Altar => AltarFloorColor,
            RoomType.Curse => CurseFloorColor,
            RoomType.Gamble => GambleFloorColor,
            RoomType.Trial => TrialFloorColor,
            _ => new Color(0.34f, 0.35f, 0.40f)
        };

        /// <summary>沿墙根一圈细边框，弱化大片纯色的单调。</summary>
        private static void BuildInlay(Transform root, Color accent)
        {
            const float inset = RoomHalf - 0.55f;
            var tint = accent * 0.55f;

            for (int s = -1; s <= 1; s += 2)
            {
                var a = VisualFactory.CreatePrimitive(PrimitiveType.Cube, tint, root,
                    new Vector3(0f, 0.015f, inset * s), new Vector3(inset * 2f, 0.03f, 0.28f));
                a.name = "Inlay";
                Object.Destroy(a.GetComponent<Collider>());

                var b = VisualFactory.CreatePrimitive(PrimitiveType.Cube, tint, root,
                    new Vector3(inset * s, 0.015f, 0f), new Vector3(0.28f, 0.03f, inset * 2f));
                b.name = "Inlay";
                Object.Destroy(b.GetComponent<Collider>());
            }
        }

        private static void BuildPillars(Transform root, FloorTheme theme, System.Random rng)
        {
            if (rng.NextDouble() > 0.72) return;

            float corner = RoomHalf - 1.9f;
            var col = Color.Lerp(theme.wall, theme.accent, 0.30f);

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    var pos = new Vector3(corner * sx, 1.6f, corner * sz);
                    var shaft = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder, col, root,
                        pos, new Vector3(0.72f, 1.6f, 0.72f));
                    shaft.name = "Pillar";

                    var cap = VisualFactory.CreatePrimitive(PrimitiveType.Cube, theme.accent, root,
                        new Vector3(pos.x, 3.05f, pos.z), new Vector3(0.95f, 0.30f, 0.95f));
                    cap.name = "PillarCap";
                    // 柱顶在 3.05 米，玩家碰不到，不需要碰撞体
                    Object.Destroy(cap.GetComponent<Collider>());
                }
            }
        }

        private static void BuildRubble(Transform root, FloorTheme theme, System.Random rng)
        {
            int count = Mathf.RoundToInt(theme.rubble * 14f);
            var col = Color.Lerp(theme.floor, theme.wall, 0.45f);

            for (int i = 0; i < count; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * (RoomHalf - 1.6f);
                float z = (float)(rng.NextDouble() * 2.0 - 1.0) * (RoomHalf - 1.6f);

                // 别堵在房间正中和门口
                if (Mathf.Abs(x) < 2.2f && Mathf.Abs(z) < 2.2f) continue;
                if (Mathf.Abs(x) < DoorWidth * 0.6f && Mathf.Abs(z) > RoomHalf - 3.2f) continue;
                if (Mathf.Abs(z) < DoorWidth * 0.6f && Mathf.Abs(x) > RoomHalf - 3.2f) continue;

                float size = 0.25f + (float)rng.NextDouble() * 0.55f;
                var rock = VisualFactory.CreatePrimitive(PrimitiveType.Cube, col, root,
                    new Vector3(x, size * 0.35f, z),
                    new Vector3(size, size * 0.7f, size * 0.9f));
                rock.name = "Rubble";
                rock.transform.localRotation = Quaternion.Euler(
                    0f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 20f - 10f);
                Object.Destroy(rock.GetComponent<Collider>());
            }
        }

        /// <summary>墙上的火盆：暖光点缀，同时提供房间轮廓。</summary>
        private static void BuildBraziers(Transform root, FloorTheme theme, System.Random rng)
        {
            float offset = (float)(rng.NextDouble() * 2.0 - 1.0) * (RoomHalf - 5f);

            for (int s = -1; s <= 1; s += 2)
            {
                float wallZ = (RoomHalf - 0.85f) * s;
                var bowl = VisualFactory.CreatePrimitive(PrimitiveType.Cylinder,
                    Color.Lerp(theme.wall, theme.accent, 0.4f), root,
                    new Vector3(offset * s, 1.55f, wallZ), new Vector3(0.5f, 0.18f, 0.5f));
                bowl.name = "Brazier";

                // 壁灯是墙面装饰、又挂在 1.55 米高，留着碰撞体只会让玩家贴着墙走时被顶住。
                // 脚下一圈没有别的障碍，去掉后贴墙通行就顺了。
                Object.Destroy(bowl.GetComponent<Collider>());

                var flame = VisualFactory.CreateGlow(theme.accent * 1.6f, root, 0.34f);
                flame.transform.localPosition = new Vector3(offset * s, 1.82f, wallZ);
                flame.name = "Flame";

                var light = flame.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = theme.accent;
                light.range = 7.5f;
                light.intensity = 1.5f;
                light.shadows = LightShadows.None;

                flame.AddComponent<BrazierGlow>().Configure(light, 1.5f, 0.34f);
            }
        }

        private static void BuildWall(Transform root, CardinalDir dir, bool withDoorGap, Color wallTint)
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
                MakeWallPiece(root, basePos, fullScale, wallTint);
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
                MakeWallPiece(root, pos, scale, wallTint);
            }

            // 门楣
            Vector3 lintelPos = basePos + Vector3.up * (WallHeight * 0.5f - 0.35f);
            Vector3 lintelScale = vertical
                ? new Vector3(DoorWidth, 0.7f, WallThickness)
                : new Vector3(WallThickness, 0.7f, DoorWidth);
            MakeWallPiece(root, lintelPos, lintelScale, wallTint);
        }

        private static int wallLayer = -1;

        /// <summary>墙体专用层。取不到（层被删）就退回 Default。</summary>
        private static int WallLayer
        {
            get
            {
                if (wallLayer < 0)
                {
                    wallLayer = LayerMask.NameToLayer("Wall");
                    if (wallLayer < 0) wallLayer = 0;
                }
                return wallLayer;
            }
        }

        private static void MakeWallPiece(Transform root, Vector3 pos, Vector3 scale, Color wallTint)
        {
            var wall = VisualFactory.CreatePrimitive(PrimitiveType.Cube, wallTint, root, pos, scale);
            wall.name = "Wall";
            wall.AddComponent<WallTag>();
            wall.layer = WallLayer;
        }
    }
}
