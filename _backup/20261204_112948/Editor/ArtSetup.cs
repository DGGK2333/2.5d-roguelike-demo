using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using RoguelikeGame.Core;

namespace RoguelikeGame.EditorTools
{
    /// <summary>
    /// 美术替换辅助：一键建目录、列清单、自检哪些资源已就位。
    /// </summary>
    public static class ArtSetup
    {
        private const string ResourcesRoot = "Assets/Resources/Art";

        private static readonly string[] Folders =
        {
            "Player", "Enemies", "Items", "Projectiles", "Props", "Effects"
        };

        private static readonly (ArtLibrary.Category cat, string key, string size)[] Manifest =
        {
            (ArtLibrary.Category.Player, "Player", "1.7m 高"),
            (ArtLibrary.Category.Projectiles, "Bullet", "0.3m"),

            (ArtLibrary.Category.Enemies, "crawler", "1.35m"),
            (ArtLibrary.Category.Enemies, "brute", "1.35m"),
            (ArtLibrary.Category.Enemies, "spitter", "1.35m"),
            (ArtLibrary.Category.Enemies, "bomber", "1.35m"),
            (ArtLibrary.Category.Enemies, "wanderer", "1.35m"),
            (ArtLibrary.Category.Enemies, "charger", "1.35m"),
            (ArtLibrary.Category.Enemies, "splitter", "1.35m"),
            (ArtLibrary.Category.Enemies, "turret", "1.35m"),
            (ArtLibrary.Category.Enemies, "armored", "1.35m"),
            (ArtLibrary.Category.Enemies, "boss", "2.8m"),

            (ArtLibrary.Category.Props, "Altar", "2.4m"),
            (ArtLibrary.Category.Props, "Spike", "1.05m"),

            (ArtLibrary.Category.Items, "thorn", "0.55m"),
            (ArtLibrary.Category.Items, "soulblade", "0.55m"),
            (ArtLibrary.Category.Items, "rage_core", "0.55m"),
            (ArtLibrary.Category.Items, "titan", "0.55m"),
            (ArtLibrary.Category.Items, "trigger", "0.55m"),
            (ArtLibrary.Category.Items, "autoloader", "0.55m"),
            (ArtLibrary.Category.Items, "heart_plate", "0.55m"),
            (ArtLibrary.Category.Items, "beast_heart", "0.55m"),
            (ArtLibrary.Category.Items, "light_boots", "0.55m"),
            (ArtLibrary.Category.Items, "gale_cloak", "0.55m"),
            (ArtLibrary.Category.Items, "barrel", "0.55m"),
            (ArtLibrary.Category.Items, "pierce_core", "0.55m"),
            (ArtLibrary.Category.Items, "lucky_coin", "0.55m"),
            (ArtLibrary.Category.Items, "dice", "0.55m"),
            (ArtLibrary.Category.Items, "crown", "0.55m"),
            (ArtLibrary.Category.Items, "pact", "0.55m"),
            (ArtLibrary.Category.Items, "organic", "0.55m"),
            (ArtLibrary.Category.Items, "twin_core", "0.55m"),
            (ArtLibrary.Category.Items, "longbow", "0.55m"),
            (ArtLibrary.Category.Items, "acid", "0.55m"),
            (ArtLibrary.Category.Items, "iron_boots", "0.55m"),
            (ArtLibrary.Category.Items, "dry_heart", "0.55m"),
            (ArtLibrary.Category.Items, "glass_cannon", "0.55m"),
            (ArtLibrary.Category.Items, "charm", "0.55m"),
            (ArtLibrary.Category.Items, "gloves", "0.55m"),
            (ArtLibrary.Category.Items, "bomb_pouch", "0.55m"),
            (ArtLibrary.Category.Items, "hourglass", "0.55m"),
            (ArtLibrary.Category.Items, "blink_stone", "0.55m"),
            (ArtLibrary.Category.Items, "barrage", "0.55m"),
            (ArtLibrary.Category.Items, "potion", "0.55m"),
            (ArtLibrary.Category.Items, "big_potion", "0.55m"),
        };

        [MenuItem("Roguelike/美术/1. 创建资源目录", false, 10)]
        public static void CreateFolders()
        {
            if (!Directory.Exists(ResourcesRoot)) Directory.CreateDirectory(ResourcesRoot);

            foreach (var folder in Folders)
            {
                string path = $"{ResourcesRoot}/{folder}";
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
            }

            AssetDatabase.Refresh();
            WriteReadme();
            Debug.Log($"[美术] 目录已创建：{ResourcesRoot}。把预制体按命名放进去即可自动生效。");
        }

        [MenuItem("Roguelike/美术/2. 检查替换状态", false, 11)]
        public static void CheckStatus()
        {
            int found = 0;
            var missing = new List<string>();

            foreach (var entry in Manifest)
            {
                if (ArtLibrary.Exists(entry.cat, entry.key))
                {
                    found++;
                }
                else
                {
                    missing.Add($"{entry.cat}/{entry.key}.prefab   （建议高度 {entry.size}）");
                }
            }

            Debug.Log($"[美术] 已就位 {found}/{Manifest.Length}。缺失清单：\n" + string.Join("\n", missing));
        }

        [MenuItem("Roguelike/美术/3. 打开资源目录", false, 12)]
        public static void OpenFolder()
        {
            CreateFolders();
            EditorUtility.RevealInFinder(ResourcesRoot);
        }

        private static void WriteReadme()
        {
            string path = $"{ResourcesRoot}/README.txt";
            var lines = new List<string>
            {
                "美术替换说明",
                "================",
                "",
                "把预制体（Prefab）放进对应子目录，文件名必须是下面这些键名，大小写敏感。",
                "没有对应文件的槽位会自动回落到占位方块，所以可以一个一个慢慢换。",
                "",
                "尺寸不用管：ArtLibrary 会按包围盒自动缩放到目标高度，并把底面对齐地面。",
                "",
                "目录 / 键名 / 建议高度",
                "-------------------------"
            };

            foreach (var entry in Manifest)
            {
                lines.Add($"{entry.cat}/{entry.key}.prefab\t{entry.size}");
            }

            lines.Add("");
            lines.Add("FBX 变预制体：把模型拖进场景 → 调整朝向（正面朝 +Z）→ 拖回此目录成 Prefab → 删除场景里的实例。");

            File.WriteAllText(path, string.Join("\n", lines));
            AssetDatabase.Refresh();
        }
    }
}
