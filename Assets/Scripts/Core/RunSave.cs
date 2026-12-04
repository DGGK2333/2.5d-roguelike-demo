using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 检查点存档：每层落地时写一次，暂停时也写一次。
    /// 粒度选「层」——地牢本身是运行时生成的 GameObject，无法整体序列化，
    /// 但「同 seed + 同层」的房间图与几何是确定性的，所以恢复 = 重建 + 回填标志位。
    /// 文件落在 persistentDataPath，不进 PlayerPrefs（那边只放局外进度）。
    /// </summary>
    [Serializable]
    public class RunSaveData
    {
        public int version = 1;

        // 局
        public int seed;
        public int floor = 1;
        public string characterId;

        // 统计
        public int coins;
        public int kills;
        public int roomsCleared;
        public int roomsDiscovered;
        public float runTime;
        public float luck;

        // 属性快照（存最终值，不重放修饰链）
        public float currentHealth;
        public float maxHealth;
        public float moveSpeed;
        public float damage;
        public float fireRate;
        public float bulletSpeed;
        public float attackRange;
        public int pierce;

        public float damageMultiplier = 1f;
        public float fireRateMultiplier = 1f;
        public float incomingMultiplier = 1f;
        public float buffDamage = 1f;
        public float buffFireRate = 1f;
        public float buffIncoming = 1f;
        public float buffMove = 1f;

        // 背包（存名字，ItemData 是运行时 ScriptableObject，引用不能跨进程）
        public string[] passives = Array.Empty<string>();
        public string[] actives = Array.Empty<string>();
        public float[] cooldowns = new float[2];

        // 房间状态
        public int[] clearedX = Array.Empty<int>();
        public int[] clearedY = Array.Empty<int>();
        public int[] visitedX = Array.Empty<int>();
        public int[] visitedY = Array.Empty<int>();
        public bool hasCurrent;
        public int currentX;
        public int currentY;

        // 诅咒（-1 = 无）
        public int curseType = -1;
        public int curseRooms;

        // 玩家世界坐标（层内续玩用；不一定落在房间中心）
        public float playerX;
        public float playerZ;

        public string savedAt = "";
    }

    public static class RunSave
    {
        private const string FileName = "run_save.json";
        private static RunSaveData pending;

        private static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSave
        {
            get
            {
                try { return File.Exists(Path); }
                catch { return false; }
            }
        }

        /// <summary>当前进程里等待恢复的载荷（切换场景后会重新读盘）。</summary>
        public static RunSaveData Pending
        {
            get
            {
                if (pending == null && HasSave) pending = Load();
                return pending;
            }
            set => pending = value;
        }

        public static void Save()
        {
            var data = Capture();
            if (data == null) return;

            try
            {
                File.WriteAllText(Path, JsonUtility.ToJson(data));
                pending = data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RunSave] 写入失败：" + e.Message);
            }
        }

        public static void Clear()
        {
            pending = null;
            try
            {
                if (File.Exists(Path)) File.Delete(Path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RunSave] 删除失败：" + e.Message);
            }
        }

        private static RunSaveData Load()
        {
            try
            {
                if (!File.Exists(Path)) return null;
                var data = JsonUtility.FromJson<RunSaveData>(File.ReadAllText(Path));
                if (data == null || data.version != 1) return null;
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RunSave] 读取失败：" + e.Message);
                return null;
            }
        }

        // ------------------------------------------------------------ 采集

        private static RunSaveData Capture()
        {
            var gm = GameManager.Instance;
            var boot = gm != null ? gm.Bootstrap : null;
            if (gm == null || boot == null) return null;
            if (gm.State != GameState.Playing && gm.State != GameState.Paused) return null;

            var player = GameUtils.Player;
            if (player == null) return null;

            var stats = player.GetComponent<PlayerStats>();
            var inv = player.GetComponent<PlayerInventory>();
            if (stats == null) return null;

            var data = new RunSaveData
            {
                seed = boot.seed,
                floor = Mathf.Max(1, gm.Stats.Floor),
                characterId = MetaProgress.SelectedCharacter,
                coins = gm.Stats.Coins,
                kills = gm.Stats.Kills,
                roomsCleared = gm.Stats.RoomsCleared,
                roomsDiscovered = gm.Stats.RoomsDiscovered,
                runTime = gm.Stats.RunTime,
                luck = gm.Stats.Luck,
                currentHealth = stats.CurrentHealth,
                maxHealth = stats.MaxHealth,
                moveSpeed = stats.MoveSpeed,
                damage = stats.Damage,
                fireRate = stats.FireRate,
                bulletSpeed = stats.BulletSpeed,
                attackRange = stats.AttackRange,
                pierce = stats.Pierce,
                damageMultiplier = stats.DamageMultiplier,
                fireRateMultiplier = stats.FireRateMultiplier,
                incomingMultiplier = stats.IncomingDamageMultiplier,
                buffDamage = stats.BuffDamageMultiplier,
                buffFireRate = stats.BuffFireRateMultiplier,
                buffIncoming = stats.BuffIncomingDamageMultiplier,
                buffMove = stats.BuffMoveSpeedMultiplier,
                savedAt = DateTime.Now.ToString("s"),
            };

            if (inv != null)
            {
                var passives = new List<string>();
                foreach (var item in inv.Passives) if (item != null) passives.Add(item.itemName);
                data.passives = passives.ToArray();

                var actives = new List<string>();
                foreach (var item in inv.Actives) if (item != null) actives.Add(item.itemName);
                data.actives = actives.ToArray();

                data.cooldowns = new[] { inv.CooldownOf(0), inv.CooldownOf(1) };
            }

            var dungeon = DungeonManager.Instance;
            if (dungeon != null)
            {
                var clearedX = new List<int>();
                var clearedY = new List<int>();
                var visitedX = new List<int>();
                var visitedY = new List<int>();

                foreach (var kv in dungeon.Rooms)
                {
                    if (kv.Value == null) continue;
                    if (kv.Value.IsCleared) { clearedX.Add(kv.Key.x); clearedY.Add(kv.Key.y); }
                    if (kv.Value.WasVisited) { visitedX.Add(kv.Key.x); visitedY.Add(kv.Key.y); }
                }

                data.clearedX = clearedX.ToArray();
                data.clearedY = clearedY.ToArray();
                data.visitedX = visitedX.ToArray();
                data.visitedY = visitedY.ToArray();

                if (dungeon.CurrentRoom != null)
                {
                    data.hasCurrent = true;
                    data.currentX = dungeon.CurrentRoom.GridPos.x;
                    data.currentY = dungeon.CurrentRoom.GridPos.y;
                }
            }

            var curse = CurseSystem.Instance;
            if (curse != null && curse.Active.HasValue)
            {
                data.curseType = (int)curse.Active.Value;
                data.curseRooms = curse.RoomsRemaining;
            }

            var pos = player.position;
            data.playerX = pos.x;
            data.playerZ = pos.z;
            return data;
        }
    }
}
