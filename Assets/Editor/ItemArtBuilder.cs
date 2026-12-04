using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using RoguelikeGame.Core;

namespace RoguelikeGame.EditorTools
{
    /// <summary>
    /// 程序化道具美术：用基础几何体拼出 30 个道具 + 场景道具 + 子弹的预制体，
    /// 直接落在 Resources/Art 的约定路径上，ArtLibrary 会自动接管，不用改任何玩法代码。
    ///
    /// 每个键位按「语义 → 剪影」设计，保证在 58° 俯视相机下一眼能区分：
    ///   钉=细锥、刃=扁长刀身、核心=球+内芯、瓶=球体+瓶颈、骰=方块+点、冠=环+尖……
    /// 之后有正式模型，把同名 prefab 覆盖掉即可，无需改代码。
    /// </summary>
    public static class ItemArtBuilder
    {
        private const string OutRoot = "Assets/Resources/Art";
        private const string MatRoot = "Assets/ArtGenerated/Materials";

        private struct Part
        {
            public PrimitiveType shape;
            public Vector3 pos;
            public Vector3 scale;
            public Vector3 euler;
            public Color color;

            public Part(PrimitiveType shape, Vector3 pos, Vector3 scale, Color color,
                Vector3 euler = default)
            {
                this.shape = shape;
                this.pos = pos;
                this.scale = scale;
                this.color = color;
                this.euler = euler;
            }
        }

        private static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        [MenuItem("Roguelike/美术/5. 生成道具与场景模型", false, 14)]
        public static void BuildAll()
        {
            EnsureFolder(MatRoot);
            EnsureFolder($"{OutRoot}/Items");
            EnsureFolder($"{OutRoot}/Props");
            EnsureFolder($"{OutRoot}/Projectiles");

            int made = 0;

            foreach (var kv in ItemSpecs())
                if (Build($"{OutRoot}/Items/{kv.Key}.prefab", kv.Key, kv.Value)) made++;

            if (Build($"{OutRoot}/Props/Altar.prefab", "Altar", AltarSpec())) made++;
            if (Build($"{OutRoot}/Props/Spike.prefab", "Spike", SpikeSpec())) made++;
            if (Build($"{OutRoot}/Projectiles/Bullet.prefab", "Bullet", BulletSpec())) made++;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[美术] 已生成 {made} 个程序化模型预制体（道具 / 祭坛 / 尖刺 / 子弹）。");
        }

        /// <summary>清掉程序化生成的模型（保留 Materials），用于重做。</summary>
        [MenuItem("Roguelike/美术/6. 清理程序化模型", false, 15)]
        public static void ClearAll()
        {
            int removed = 0;
            foreach (var key in ItemSpecs().Keys)
            {
                string path = $"{OutRoot}/Items/{key}.prefab";
                if (AssetDatabase.DeleteAsset(path)) removed++;
            }

            foreach (var name in new[] { "Altar", "Spike" })
                if (AssetDatabase.DeleteAsset($"{OutRoot}/Props/{name}.prefab")) removed++;

            if (AssetDatabase.DeleteAsset($"{OutRoot}/Projectiles/Bullet.prefab")) removed++;

            AssetDatabase.Refresh();
            Debug.Log($"[美术] 已清理 {removed} 个程序化模型。");
        }

        // ---------------- 构建 ----------------

        private static bool Build(string path, string name, List<Part> parts)
        {
            if (parts == null || parts.Count == 0) return false;

            var root = new GameObject(name);

            foreach (var part in parts)
            {
                var go = GameObject.CreatePrimitive(part.shape);
                go.name = part.shape.ToString();
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = part.pos;
                go.transform.localScale = part.scale;
                if (part.euler != Vector3.zero)
                    go.transform.localRotation = Quaternion.Euler(part.euler);

                // 预制体里不需要碰撞，玩法层自己加
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);

                var renderer = go.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = MaterialFor(part.color);
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }

            // 居中到原点：ArtLibrary 会整体缩放并贴地，这里保证包围盒对称
            RecenterXZ(root);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return true;
        }

        /// <summary>把子物体的水平重心移到父原点，避免模型偏向一侧。</summary>
        private static void RecenterXZ(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

            var offset = new Vector3(bounds.center.x, 0f, bounds.center.z);
            if (offset.sqrMagnitude < 0.000001f) return;

            foreach (Transform child in root.transform)
                child.position -= offset;
        }

        private static Material MaterialFor(Color color)
        {
            string hex = ColorUtility.ToHtmlStringRGB(color);
            if (matCache.TryGetValue(hex, out var cached) && cached != null) return cached;

            string path = $"{MatRoot}/M_{hex}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (mat == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                mat.color = color;
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.32f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", color.a > 0.99f ? 0.45f : 0.15f);
                AssetDatabase.CreateAsset(mat, path);
            }

            matCache[hex] = mat;
            return mat;
        }

        // ---------------- 道具剪影 ----------------

        private static Dictionary<string, List<Part>> ItemSpecs()
        {
            var d = new Dictionary<string, List<Part>>();

            // 颜色：按道具语义取色，与 ItemData.iconColor 同色系但更饱和
            Color red = new Color(0.86f, 0.20f, 0.22f);
            Color paleRed = new Color(0.93f, 0.42f, 0.40f);
            Color blue = new Color(0.30f, 0.62f, 0.92f);
            Color cyan = new Color(0.40f, 0.86f, 0.95f);
            Color green = new Color(0.34f, 0.80f, 0.46f);
            Color lime = new Color(0.68f, 0.86f, 0.30f);
            Color gold = new Color(0.96f, 0.80f, 0.26f);
            Color purple = new Color(0.62f, 0.30f, 0.88f);
            Color steel = new Color(0.62f, 0.66f, 0.74f);
            Color bone = new Color(0.88f, 0.86f, 0.78f);
            Color orange = new Color(0.98f, 0.52f, 0.18f);

            // ---- 伤害系 ----
            // 痛苦之钉：一根斜插的细锥
            d["thorn"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.16f, 0f), new Vector3(0.30f, 0.10f, 0.30f), steel),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(0.11f, 0.22f, 0.11f), steel),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f), new Vector3(0.10f, 0.16f, 0.10f), paleRed,
                    new Vector3(0f, 0f, 45f)),
            };

            // 裂魂之刃：扁长刀身 + 护手
            d["soulblade"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.10f, 0f), new Vector3(0.14f, 0.20f, 0.14f), bone),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.06f, 0.12f), gold),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.16f, 0.44f, 0.05f), cyan),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.70f, 0f), new Vector3(0.10f, 0.12f, 0.05f), cyan,
                    new Vector3(0f, 0f, 45f)),
            };

            // 狂怒核心：球体 + 内部亮芯
            d["rage_core"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.30f, 0f), new Vector3(0.52f, 0.52f, 0.52f), red),
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.30f, 0f), new Vector3(0.26f, 0.26f, 0.26f),
                    new Color(1f, 0.55f, 0.30f)),
            };

            // 泰坦之力：厚重方块 + 四角铆钉
            d["titan"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.56f, 0.56f, 0.56f), purple),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, 0.29f), new Vector3(0.20f, 0.20f, 0.04f), gold),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, -0.29f), new Vector3(0.20f, 0.20f, 0.04f), gold),
            };

            // ---- 射速系 ----
            // 快速扳机：小圆柱 + 扳机片
            d["trigger"] = new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.30f, 0f), new Vector3(0.34f, 0.10f, 0.34f), steel,
                    new Vector3(0f, 0f, 90f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.18f, 0.10f), new Vector3(0.08f, 0.24f, 0.10f), gold,
                    new Vector3(20f, 0f, 0f)),
            };

            // 连发装置：环形弹仓
            d["autoloader"] = new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.30f, 0f), new Vector3(0.50f, 0.12f, 0.50f), steel),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.30f, 0f), new Vector3(0.30f, 0.14f, 0.30f), blue),
                new Part(PrimitiveType.Cube, new Vector3(0.20f, 0.30f, 0f), new Vector3(0.08f, 0.30f, 0.08f), gold),
                new Part(PrimitiveType.Cube, new Vector3(-0.20f, 0.30f, 0f), new Vector3(0.08f, 0.30f, 0.08f), gold),
            };

            // ---- 生存系 ----
            // 铁皮护心：心形（双球 + 下锥）+ 铁板
            d["heart_plate"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(-0.13f, 0.36f, 0f), new Vector3(0.28f, 0.28f, 0.20f), green),
                new Part(PrimitiveType.Sphere, new Vector3(0.13f, 0.36f, 0f), new Vector3(0.28f, 0.28f, 0.20f), green),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.20f, 0f), new Vector3(0.34f, 0.34f, 0.18f), green,
                    new Vector3(0f, 0f, 45f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.36f, 0.10f), new Vector3(0.42f, 0.06f, 0.04f), steel),
            };

            // 巨兽之心：大心 + 血管
            d["beast_heart"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(-0.17f, 0.40f, 0f), new Vector3(0.36f, 0.36f, 0.26f), red),
                new Part(PrimitiveType.Sphere, new Vector3(0.17f, 0.40f, 0f), new Vector3(0.36f, 0.36f, 0.26f), red),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.20f, 0f), new Vector3(0.44f, 0.44f, 0.24f), red,
                    new Vector3(0f, 0f, 45f)),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.60f, 0f), new Vector3(0.08f, 0.14f, 0.08f), paleRed),
            };

            // 轻盈之靴：两只小靴
            d["light_boots"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(-0.14f, 0.16f, 0f), new Vector3(0.18f, 0.26f, 0.30f), lime),
                new Part(PrimitiveType.Cube, new Vector3(-0.14f, 0.06f, 0.06f), new Vector3(0.20f, 0.08f, 0.38f), lime),
                new Part(PrimitiveType.Cube, new Vector3(0.14f, 0.16f, 0f), new Vector3(0.18f, 0.26f, 0.30f), lime),
                new Part(PrimitiveType.Cube, new Vector3(0.14f, 0.06f, 0.06f), new Vector3(0.20f, 0.08f, 0.38f), lime),
            };

            // 铁靴：同轮廓但更重、带金属边
            d["iron_boots"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(-0.15f, 0.20f, 0f), new Vector3(0.22f, 0.34f, 0.32f), steel),
                new Part(PrimitiveType.Cube, new Vector3(-0.15f, 0.06f, 0.08f), new Vector3(0.24f, 0.10f, 0.42f), steel),
                new Part(PrimitiveType.Cube, new Vector3(0.15f, 0.20f, 0f), new Vector3(0.22f, 0.34f, 0.32f), steel),
                new Part(PrimitiveType.Cube, new Vector3(0.15f, 0.06f, 0.08f), new Vector3(0.24f, 0.10f, 0.42f), steel),
            };

            // 疾风斗篷：一片弧起来的布
            d["gale_cloak"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(0.36f, 0.14f, 0.16f), green),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, -0.06f), new Vector3(0.50f, 0.34f, 0.06f), green,
                    new Vector3(-12f, 0f, 0f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.10f, -0.12f), new Vector3(0.56f, 0.18f, 0.06f), lime,
                    new Vector3(-22f, 0f, 0f)),
            };

            // ---- 弹道系 ----
            // 加长枪管
            d["barrel"] = new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.30f, 0f), new Vector3(0.14f, 0.46f, 0.14f), steel,
                    new Vector3(90f, 0f, 0f)),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.30f, -0.20f), new Vector3(0.20f, 0.10f, 0.20f), gold,
                    new Vector3(90f, 0f, 0f)),
            };

            // 穿透弹芯：三层锥
            d["pierce_core"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.10f, 0f), new Vector3(0.26f, 0.08f, 0.26f), steel),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.16f, 0.24f, 0.16f), cyan,
                    new Vector3(0f, 45f, 0f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(0.10f, 0.18f, 0.10f), cyan,
                    new Vector3(0f, 45f, 0f)),
            };

            // 长弓：弧 + 弦
            d["longbow"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.34f, 0.16f), new Vector3(0.06f, 0.52f, 0.06f), bone,
                    new Vector3(-16f, 0f, 0f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.34f, -0.16f), new Vector3(0.06f, 0.52f, 0.06f), bone,
                    new Vector3(16f, 0f, 0f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), new Vector3(0.02f, 0.54f, 0.02f), gold),
            };

            // 强酸弹头：球 + 滴落
            d["acid"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.36f, 0f), new Vector3(0.40f, 0.40f, 0.40f), lime),
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.16f, 0.22f, 0.16f), lime),
            };

            // 双生弹芯：两颗球并排
            d["twin_core"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(-0.14f, 0.30f, 0f), new Vector3(0.30f, 0.30f, 0.30f), cyan),
                new Part(PrimitiveType.Sphere, new Vector3(0.14f, 0.30f, 0f), new Vector3(0.30f, 0.30f, 0.30f), cyan),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f), new Vector3(0.16f, 0.06f, 0.06f), gold),
            };

            // ---- 幸运系 ----
            d["lucky_coin"] = new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.30f, 0f), new Vector3(0.42f, 0.06f, 0.42f), gold,
                    new Vector3(90f, 0f, 0f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.30f, 0.04f), new Vector3(0.12f, 0.12f, 0.04f),
                    new Color(1f, 0.95f, 0.6f), new Vector3(0f, 0f, 45f)),
            };

            // 赌徒之骰：方块 + 点
            d["dice"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.44f, 0.44f), bone,
                    new Vector3(0f, 20f, 8f)),
                new Part(PrimitiveType.Sphere, new Vector3(-0.08f, 0.14f, 0.23f), Vector3.one * 0.08f, red),
                new Part(PrimitiveType.Sphere, new Vector3(0.08f, 0.14f, 0.23f), Vector3.one * 0.08f, red),
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.28f, 0.23f), Vector3.one * 0.08f, red),
            };

            d["charm"] = new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.46f, 0f), new Vector3(0.05f, 0.12f, 0.05f), gold),
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.28f, 0f), new Vector3(0.30f, 0.30f, 0.30f), gold),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, 0.12f), new Vector3(0.14f, 0.14f, 0.04f), purple,
                    new Vector3(0f, 0f, 45f)),
            };

            // ---- 组合/传奇 ----
            // 暴君王冠：环 + 尖
            d["crown"] = new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.20f, 0f), new Vector3(0.50f, 0.10f, 0.50f), gold),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.40f, 0.20f), new Vector3(0.10f, 0.24f, 0.10f), gold,
                    new Vector3(0f, 0f, 45f)),
                new Part(PrimitiveType.Cube, new Vector3(0.20f, 0.40f, -0.12f), new Vector3(0.10f, 0.24f, 0.10f), gold,
                    new Vector3(0f, 0f, 45f)),
                new Part(PrimitiveType.Cube, new Vector3(-0.20f, 0.40f, -0.12f), new Vector3(0.10f, 0.24f, 0.10f), gold,
                    new Vector3(0f, 0f, 45f)),
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.16f, 0.22f), Vector3.one * 0.10f, red),
            };

            // 献祭契约：卷轴 + 血印
            d["pact"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.44f, 0.04f), bone),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f), new Vector3(0.10f, 0.24f, 0.10f), bone,
                    new Vector3(0f, 0f, 90f)),
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.26f, 0.04f), new Vector3(0.16f, 0.16f, 0.06f), red),
            };

            // 完美有机体：多球团簇
            d["organic"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.30f, 0f), new Vector3(0.40f, 0.40f, 0.40f),
                    new Color(0.95f, 0.70f, 0.88f)),
                new Part(PrimitiveType.Sphere, new Vector3(0.16f, 0.44f, 0.10f), Vector3.one * 0.20f, gold),
                new Part(PrimitiveType.Sphere, new Vector3(-0.16f, 0.18f, -0.08f), Vector3.one * 0.18f, cyan),
            };

            // 玻璃大炮：细高玻璃管
            d["glass_cannon"] = new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.26f, 0.30f, 0.26f),
                    new Color(0.80f, 0.92f, 1f)),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.58f, 0f), new Vector3(0.14f, 0.16f, 0.14f),
                    new Color(0.80f, 0.92f, 1f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.10f, 0f), new Vector3(0.36f, 0.10f, 0.36f), steel),
            };

            // 干瘪心脏：小而皱
            d["dry_heart"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(-0.09f, 0.28f, 0f), new Vector3(0.20f, 0.20f, 0.16f),
                    new Color(0.62f, 0.26f, 0.30f)),
                new Part(PrimitiveType.Sphere, new Vector3(0.09f, 0.28f, 0f), new Vector3(0.20f, 0.20f, 0.16f),
                    new Color(0.62f, 0.26f, 0.30f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.18f, 0f), new Vector3(0.24f, 0.24f, 0.16f),
                    new Color(0.62f, 0.26f, 0.30f), new Vector3(0f, 0f, 45f)),
            };

            d["gloves"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(-0.13f, 0.28f, 0f), new Vector3(0.20f, 0.30f, 0.34f), orange),
                new Part(PrimitiveType.Cube, new Vector3(0.13f, 0.28f, 0f), new Vector3(0.20f, 0.30f, 0.34f), orange),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.10f, 0f), new Vector3(0.44f, 0.06f, 0.16f), gold),
            };

            // ---- 主动 ----
            // 爆破囊：袋 + 引线
            d["bomb_pouch"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.26f, 0f), new Vector3(0.44f, 0.40f, 0.44f), orange),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.48f, 0f), new Vector3(0.10f, 0.08f, 0.10f), gold),
                new Part(PrimitiveType.Cube, new Vector3(0.06f, 0.58f, 0f), new Vector3(0.02f, 0.14f, 0.02f), bone,
                    new Vector3(0f, 0f, -25f)),
            };

            // 时间沙漏：两个锥对顶
            d["hourglass"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.40f, 0.08f, 0.40f), gold),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.54f, 0f), new Vector3(0.40f, 0.08f, 0.40f), gold),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(0.28f, 0.10f, 0.28f), blue,
                    new Vector3(0f, 0f, 180f)),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.28f, 0.10f, 0.28f), blue),
            };

            // 闪现石：水晶
            d["blink_stone"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.20f, 0f), new Vector3(0.22f, 0.34f, 0.22f), cyan,
                    new Vector3(0f, 45f, 0f)),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.44f, 0f), new Vector3(0.14f, 0.20f, 0.14f), cyan,
                    new Vector3(0f, 45f, 0f)),
                new Part(PrimitiveType.Cube, new Vector3(0.14f, 0.14f, 0.10f), new Vector3(0.10f, 0.16f, 0.10f), cyan,
                    new Vector3(0f, 45f, 0f)),
            };

            // 弹幕风暴：一簇小方块
            d["barrage"] = new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f), new Vector3(0.18f, 0.18f, 0.18f), gold),
                new Part(PrimitiveType.Cube, new Vector3(0.18f, 0.30f, 0.10f), new Vector3(0.14f, 0.14f, 0.14f), orange),
                new Part(PrimitiveType.Cube, new Vector3(-0.18f, 0.30f, 0.10f), new Vector3(0.14f, 0.14f, 0.14f), orange),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.30f, -0.20f), new Vector3(0.14f, 0.14f, 0.14f), orange),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(0.12f, 0.12f, 0.12f), gold),
            };

            // ---- 消耗品 ----
            // 治疗药剂：瓶身 + 瓶颈 + 软木塞
            d["potion"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), new Vector3(0.34f, 0.34f, 0.34f), green),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.44f, 0f), new Vector3(0.14f, 0.10f, 0.14f),
                    new Color(0.55f, 0.95f, 0.60f)),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.54f, 0f), new Vector3(0.12f, 0.06f, 0.12f), bone),
            };

            d["big_potion"] = new List<Part>
            {
                new Part(PrimitiveType.Sphere, new Vector3(0f, 0.26f, 0f), new Vector3(0.46f, 0.46f, 0.46f), green),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f), new Vector3(0.16f, 0.12f, 0.16f),
                    new Color(0.55f, 0.95f, 0.60f)),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.64f, 0f), new Vector3(0.14f, 0.06f, 0.14f), gold),
            };

            return d;
        }

        // ---------------- 场景道具 ----------------

        /// <summary>祭坛：石台 + 立柱 + 悬浮发光核心。</summary>
        private static List<Part> AltarSpec()
        {
            Color stone = new Color(0.42f, 0.42f, 0.48f);
            Color rune = new Color(0.62f, 0.34f, 0.92f);

            return new List<Part>
            {
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(0.90f, 0.06f, 0.90f), stone),
                new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.30f, 0f), new Vector3(0.60f, 0.20f, 0.60f), stone),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.62f, 0f), new Vector3(0.26f, 0.46f, 0.26f), stone),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.14f), new Vector3(0.08f, 0.30f, 0.02f), rune),
                new Part(PrimitiveType.Sphere, new Vector3(0f, 1.02f, 0f), new Vector3(0.30f, 0.30f, 0.30f), rune),
            };
        }

        /// <summary>尖刺：底座 + 三根锥。</summary>
        private static List<Part> SpikeSpec()
        {
            Color steel = new Color(0.58f, 0.60f, 0.66f);
            Color dark = new Color(0.30f, 0.30f, 0.34f);

            return new List<Part>
            {
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.03f, 0f), new Vector3(0.60f, 0.06f, 0.60f), dark),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0.20f, 0f), new Vector3(0.14f, 0.34f, 0.14f), steel,
                    new Vector3(0f, 0f, 45f)),
                new Part(PrimitiveType.Cube, new Vector3(0.20f, 0.14f, 0.14f), new Vector3(0.10f, 0.24f, 0.10f), steel,
                    new Vector3(0f, 0f, 45f)),
                new Part(PrimitiveType.Cube, new Vector3(-0.20f, 0.14f, -0.14f), new Vector3(0.10f, 0.24f, 0.10f), steel,
                    new Vector3(0f, 0f, 45f)),
            };
        }

        /// <summary>子弹：尖头能量弹。</summary>
        private static List<Part> BulletSpec()
        {
            Color core = new Color(0.55f, 0.92f, 1f);

            return new List<Part>
            {
                new Part(PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.22f, core),
                new Part(PrimitiveType.Cube, new Vector3(0f, 0f, 0.14f), new Vector3(0.10f, 0.10f, 0.16f), core,
                    new Vector3(0f, 45f, 45f)),
            };
        }

        // ---------------- 工具 ----------------

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path);
            string leaf = Path.GetFileName(path);

            if (!string.IsNullOrEmpty(parent))
            {
                parent = parent.Replace('\\', '/');
                if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }
    }
}
