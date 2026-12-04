using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RoguelikeGame.Core;

namespace RoguelikeGame.EditorTools
{
    /// <summary>
    /// 把 glTF 模型做成带 legacy Animation 的预制体。
    /// 导入的剪辑不能直接标 legacy，必须先复制成独立资产。
    /// </summary>
    public static class ArtPrefabBuilder
    {
        private const string SourceRoot = "Assets/ArtSource/Characters";
        private const string ClipRoot = "Assets/ArtSource/GeneratedClips";
        private const string OutRoot = "Assets/Resources/Art";

        private static readonly (string key, string model)[] Enemies =
        {
            ("crawler", "blocky_09_zombie"),
            ("brute", "blocky_06_pirate"),
            ("spitter", "blocky_05_wizard"),
            ("bomber", "blocky_07_astronaut"),
            ("wanderer", "blocky_19_princess"),
            ("charger", "blocky_03_knight"),
            ("splitter", "blocky_08_robot"),
            ("turret", "blocky_05_wizard"),
            ("armored", "blocky_06_pirate"),
            ("boss", "blocky_03_knight"),
            // 三种 Boss 各自的形态：巨像=骑士、术士=法师、母体=机器人
            ("boss_arcanist", "blocky_05_wizard"),
            ("boss_summoner", "blocky_08_robot"),
        };

        private static readonly HashSet<string> LoopClips = new HashSet<string> { "idle", "walk", "run", "fall" };

        [MenuItem("Roguelike/美术/4. 生成带动画的预制体", false, 13)]
        public static void BuildAll()
        {
            EnsureFolder(OutRoot + "/Player");
            EnsureFolder(OutRoot + "/Enemies");

            int made = 0;
            if (BuildOne("Player", "Player", "blocky_01_hero")) made++;
            foreach (var e in Enemies)
            {
                if (BuildOne("Enemies", e.key, e.model)) made++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[美术] 已生成 {made} 个带动画的预制体。");
        }

        private static bool BuildOne(string category, string key, string modelName)
        {
            string modelPath = $"{SourceRoot}/{modelName}.glb";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (source == null)
            {
                Debug.LogWarning($"[美术] 找不到模型 {modelPath}");
                return false;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);

            var animator = instance.GetComponent<Animator>();
            if (animator != null) Object.DestroyImmediate(animator);

            var animation = instance.GetComponent<Animation>();
            if (animation == null) animation = instance.AddComponent<Animation>();

            var clips = CollectLegacyClips(modelName);
            foreach (var clip in clips)
            {
                animation.AddClip(clip, clip.name);
            }

            animation.playAutomatically = true;
            animation.wrapMode = WrapMode.Loop;

            var idle = clips.Find(c => c.name == "idle");
            if (idle != null)
            {
                animation.clip = idle;
                animation.Play("idle");
            }

            if (instance.GetComponent<ModelAnimator>() == null)
                instance.AddComponent<ModelAnimator>();

            string path = $"{OutRoot}/{category}/{key}.prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return true;
        }

        /// <summary>把导入的剪辑复制成可标 legacy 的独立资产。</summary>
        private static List<AnimationClip> CollectLegacyClips(string modelName)
        {
            string folder = $"{ClipRoot}/{modelName}";
            EnsureFolder(folder);

            var result = new List<AnimationClip>();
            var imported = new List<AnimationClip>();

            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath($"{SourceRoot}/{modelName}.glb"))
            {
                if (asset is AnimationClip c && !c.name.StartsWith("__preview__")) imported.Add(c);
            }

            foreach (var src in imported)
            {
                string path = $"{folder}/{src.name}.anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

                AnimationClip copy;
                if (existing != null)
                {
                    copy = existing;
                }
                else
                {
                    copy = Object.Instantiate(src);
                    copy.name = src.name;
                    copy.legacy = true;
                    copy.wrapMode = LoopClips.Contains(src.name) ? WrapMode.Loop : WrapMode.ClampForever;
                    AssetDatabase.CreateAsset(copy, path);
                }

                if (!copy.legacy)
                {
                    copy.legacy = true;
                    EditorUtility.SetDirty(copy);
                }

                result.Add(copy);
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
