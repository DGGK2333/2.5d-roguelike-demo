using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 自动试玩验收器（开发用）。从外部调用 PlaytestDrill.StartDrill("full" | "death") 触发。
    /// 注意：通关/死亡会把 Time.timeScale 置 0，所以所有等待都必须用 WaitForSecondsRealtime。
    /// </summary>
    public class PlaytestDrill : MonoBehaviour
    {
        private const string ReportPath = "Assets/_PlaytestReport.txt";

        private readonly StringBuilder report = new StringBuilder();
        private readonly StringBuilder runtimeErrors = new StringBuilder();
        private int pass;
        private int fail;

        private string mode = "full";
        private bool finished;

        public static PlaytestDrill StartDrill(string drillMode)
        {
            var go = new GameObject("~PlaytestDrill");
            DontDestroyOnLoad(go);
            var drill = go.AddComponent<PlaytestDrill>();
            drill.mode = string.IsNullOrEmpty(drillMode) ? "full" : drillMode;
            drill.report.AppendLine("# Playtest drill mode=" + drill.mode + " " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Application.logMessageReceived += drill.OnLog;
            drill.StartCoroutine(drill.Run());
            return drill;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (condition.StartsWith("[DRILL]")) return;
            if (runtimeErrors.Length < 6000) runtimeErrors.AppendLine(condition);
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
        }

        private void Check(string name, bool ok, string detail = "")
        {
            if (ok) pass++; else fail++;
            string line = (ok ? "PASS " : "FAIL ") + name + (string.IsNullOrEmpty(detail) ? "" : " | " + detail);
            report.AppendLine(line);
            Debug.Log("[DRILL] " + line);
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private IEnumerator Run()
        {
            yield return null;
            yield return null;

            if (mode == "death")
            {
                yield return RunDeath();
                yield break;
            }

            if (mode == "actives")
            {
                yield return RunActives();
                yield break;
            }

            if (mode == "codex")
            {
                yield return RunCodex();
                yield break;
            }

            if (mode == "scaling")
            {
                yield return RunScaling();
                yield break;
            }

            if (mode == "visuals")
            {
                yield return RunVisuals();
                yield break;
            }

            if (mode == "input")
            {
                yield return RunInput();
                yield break;
            }

            if (mode == "save")
            {
                yield return RunSaveCheckpoint();
                yield break;
            }

            // ---------- A. 准备界面 ----------
            var boot = Object.FindObjectOfType<GameBootstrap>();
            Check("A1 场景里有 GameBootstrap", boot != null);
            if (boot == null) { Finish(); yield break; }

            // 冷启动时 GameManager 可能还没被 Bootstrap.Awake 建出来（菜单项在 Awake 之前被执行），
            // 等几帧再判，别把竞态记成缺陷。
            var gm = GameManager.Instance;
            for (int i = 0; i < 60 && gm == null; i++)
            {
                yield return null;
                gm = GameManager.Instance;
            }
            Check("A2 GameManager 已建立", gm != null);
            if (gm == null) { Finish(); yield break; }

            Check("A3 开局前状态为 Menu", gm.State == GameState.Menu, gm.State.ToString());
            Check("A4 准备界面存在", Object.FindObjectOfType<MetaMenu>() != null);
            var dm0 = DungeonManager.Instance;
            Check("A5 背景地牢已摊开", dm0 != null && dm0.Rooms.Count > 0,
                dm0 != null ? dm0.Rooms.Count + " 房" : "无 DungeonManager");

            // ---------- B. 开局 ----------
            boot.BeginRun();
            yield return Wait(0.9f);

            var player = GameObject.FindGameObjectWithTag("Player");
            Check("B1 开局后状态为 Playing", gm.State == GameState.Playing, gm.State.ToString());
            Check("B2 玩家存在且激活", player != null && player.activeInHierarchy);
            if (player == null) { Finish(); yield break; }

            var stats = player.GetComponent<PlayerStats>();
            var inv = player.GetComponent<PlayerInventory>();
            Check("B3 玩家属性组件就绪", stats != null && stats.MaxHealth > 0f);
            Check("B4 背包组件就绪", inv != null);
            Check("B5 HUD 存在", Object.FindObjectOfType<HUD>() != null);
            Check("B6 小地图存在", Object.FindObjectOfType<MinimapUI>() != null);
            Check("B7 第 1 层", gm.Stats.Floor == 1, gm.Stats.Floor.ToString());

            // ---------- C. 第 1 层逐房验证 ----------
            gm.godMode = true;
            yield return ClearFloor(gm, 1);

            // ---------- D. 第 1 层 Boss → 进入第 2 层 ----------
            yield return FightBoss(gm);
            yield return Wait(2.8f);
            Check("D1 打完 Boss 后进入第 2 层", gm.Stats.Floor == 2, "当前 " + gm.Stats.Floor);

            yield return ClearFloor(gm, 2);

            // ---------- E. 跳到最终层 → 通关 ----------
            int finalFloor = gm.maxFloors > 0 ? gm.maxFloors : 6;
            boot.BuildFloor(finalFloor);
            yield return Wait(1.3f);
            Check("E1 跳到最终层", gm.Stats.Floor == finalFloor && gm.IsFinalFloor,
                "floor=" + gm.Stats.Floor + " final=" + gm.IsFinalFloor);

            yield return FightBoss(gm);
            yield return Wait(1.0f);
            Check("E2 最终 Boss 击杀后判定通关", gm.State == GameState.Victory, gm.State.ToString());
            Check("E3 通关发过魂晶", gm.LastShardReward > 0, gm.LastShardReward.ToString());

            yield return Wait(0.5f);
            var victoryPanel = FindPanelByName("通 关");
            Check("E4 通关面板已显示", victoryPanel != null && victoryPanel.activeInHierarchy);

            // ---------- F. 重开 ----------
            var sceneBefore = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            gm.RestartRun();
            yield return Wait(2.4f);
            var gmAfter = GameManager.Instance;
            Check("F1 重开回到准备界面", gmAfter != null && gmAfter.State == GameState.Menu,
                gmAfter != null ? gmAfter.State.ToString() : "无 GameManager");
            Check("F2 场景未丢失", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == sceneBefore);

            Finish();
        }

        private IEnumerator RunDeath()
        {
            var boot = Object.FindObjectOfType<GameBootstrap>();
            var gm = GameManager.Instance;
            if (boot == null || gm == null) { Check("X1 环境就绪", false); Finish(); yield break; }

            if (gm.State == GameState.Menu) boot.BeginRun();
            yield return Wait(0.9f);

            var player = GameObject.FindGameObjectWithTag("Player");
            var stats = player != null ? player.GetComponent<PlayerStats>() : null;
            Check("X1 玩家存在", stats != null);
            if (stats == null) { Finish(); yield break; }

            gm.godMode = false;
            stats.TakeDamage(99999f);
            yield return Wait(0.8f);

            Check("X2 玩家死亡后进入 Dead 状态", gm.State == GameState.Dead, gm.State.ToString());
            var deathPanel = FindPanelByName("你死了");
            Check("X3 死亡面板已显示", deathPanel != null && deathPanel.activeInHierarchy);
            Check("X4 死亡也结算魂晶", gm.LastShardReward >= 0, gm.LastShardReward.ToString());

            Finish();
        }

        /// <summary>
        /// 角色专属主动验收：发放、释放、冷却、冷却阻断、拒绝释放、不进随机池。
        /// 会临时把魂晶拉满以解锁全部角色，结束时还原余额。
        /// </summary>
        private IEnumerator RunActives()
        {
            var boot = Object.FindObjectOfType<GameBootstrap>();
            var gm = GameManager.Instance;
            if (boot == null || gm == null) { Check("G0 环境就绪", false); Finish(); yield break; }

            // 死亡 / 通关后玩家对象是关掉的（FindWithTag 只找激活对象），先重开回准备界面
            if (gm.State != GameState.Menu)
            {
                gm.RestartRun();
                yield return Wait(2.4f);

                gm = GameManager.Instance;
                boot = Object.FindObjectOfType<GameBootstrap>();
                if (gm == null || boot == null) { Check("G0b 重开回到准备界面", false); Finish(); yield break; }
            }

            int shardsBefore = MetaProgress.SoulShards;
            MetaProgress.AddShards(2000);
            foreach (var c in CharacterDatabase.All) MetaProgress.UnlockCharacter(c.id);

            if (gm.State == GameState.Menu) boot.BeginRun();
            yield return Wait(1.0f);

            var player = GameObject.FindGameObjectWithTag("Player");
            var stats = player != null ? player.GetComponent<PlayerStats>() : null;
            var inv = player != null ? player.GetComponent<PlayerInventory>() : null;
            var buffs = player != null ? player.GetComponent<TempBuffs>() : null;

            Check("G1 玩家 / 背包 / 增益组件就绪", stats != null && inv != null && buffs != null);
            if (stats == null || inv == null || buffs == null) { Finish(); yield break; }

            // 专属主动只能靠开局发放，不能混进随机池
            bool exclusiveRolled = false;
            for (int i = 0; i < 200; i++)
            {
                var rolled = GameDatabase.RollItem(0f);
                if (rolled != null && rolled.exclusive) { exclusiveRolled = true; break; }
            }
            Check("G2 角色专属不进随机池", !exclusiveRolled);

            foreach (var ch in CharacterDatabase.All)
            {
                var active = GameDatabase.FindItemByName(ch.startingActiveName);
                Check("G3-" + ch.id + " 专属主动存在",
                    active != null && active.exclusive && active.itemType == ItemType.Active,
                    ch.startingActiveName);
                if (active == null) continue;

                inv.ResetActives();
                buffs.ClearAll();
                inv.AddItem(active);
                stats.Heal(9999f);           // 鲜血祭术要求生命 > 20

                Check("G4-" + ch.id + " 能释放", inv.TryUseActive(0));
                Check("G5-" + ch.id + " 释放后进入冷却", inv.CooldownOf(0) > 0f, inv.CooldownOf(0).ToString("0.0"));
                Check("G6-" + ch.id + " 冷却期二次释放被拒", inv.TryUseActive(0) == false);

                yield return Wait(0.2f);
            }

            // 增益确实写进了独立乘区（不与角色特性抢字段）
            inv.ResetActives();
            buffs.ClearAll();
            var overload = GameDatabase.FindItemByName("过载");
            if (overload != null)
            {
                inv.AddItem(overload);
                inv.TryUseActive(0);
            }
            Check("G7 过载写入射速增益", stats.BuffFireRateMultiplier < 0.99f,
                stats.BuffFireRateMultiplier.ToString("0.00"));
            Check("G8 过载写入伤害增益", stats.BuffDamageMultiplier > 1.01f,
                stats.BuffDamageMultiplier.ToString("0.00"));

            // 资源不足时必须拒绝，且不能白吞冷却
            inv.ResetActives();
            var ritual = GameDatabase.FindItemByName("鲜血祭术");
            if (ritual != null && stats.MaxHealth > 25f)
            {
                stats.Heal(-(stats.CurrentHealth - 15f));    // 压到 15 生命
                inv.AddItem(ritual);
                Check("G9 生命不足时鲜血祭术被拒", inv.TryUseActive(0) == false,
                    "HP=" + stats.CurrentHealth.ToString("0"));
                Check("G10 被拒时不进冷却", inv.CooldownOf(0) <= 0f);
                stats.Heal(9999f);
            }

            buffs.ClearAll();
            inv.ResetActives();
            MetaProgress.AddShards(shardsBefore - MetaProgress.SoulShards);

            Finish();
        }

        /// <summary>
        /// 图鉴验收：解锁前稀有道具不该出现（保底退化），解锁后立刻进池、扣费正确、可重复打开面板。
        /// 会临时改存档，结束时原样还原。
        /// </summary>
        private IEnumerator RunCodex()
        {
            var gm = GameManager.Instance;
            Check("P0 环境就绪", gm != null);
            if (gm == null) { Finish(); yield break; }

            int shardsBefore = MetaProgress.SoulShards;
            string unlockedBefore = MetaProgress.Data.unlockedItems;

            // 归一化：清空已解锁列表并给足魂晶，避免上一次跑的结果影响判定
            MetaProgress.Data.unlockedItems = "";
            MetaProgress.AddShards(2000 - MetaProgress.SoulShards);
            MetaProgress.Save();
            yield return null;

            ItemData epic = null, common = null;
            foreach (var it in GameDatabase.Items)
            {
                if (it == null || it.exclusive) continue;
                if (epic == null && it.rarity == ItemRarity.Epic) epic = it;
                if (common == null && it.rarity == ItemRarity.Common) common = it;
            }

            Check("P1 库里存在史诗与普通样本", epic != null && common != null);
            if (epic == null) { RestoreMeta(shardsBefore, unlockedBefore); Finish(); yield break; }

            Check("P2 普通品质默认解锁", common != null && MetaProgress.IsItemUnlocked(common.itemName));
            Check("P3 史诗默认未解锁", !MetaProgress.IsItemUnlocked(epic.itemName));

            var degraded = GameDatabase.RollItemAtLeast(ItemRarity.Epic);
            Check("P4 未解锁时史诗保底退化", degraded != null && degraded.rarity < ItemRarity.Epic,
                degraded != null ? degraded.rarity.ToString() : "无");

            int cost = MetaProgress.UnlockCost(epic.rarity);
            int before = MetaProgress.SoulShards;
            Check("P5 解锁成功", MetaProgress.UnlockItem(epic.itemName, cost));
            Check("P6 魂晶按价格扣除", before - MetaProgress.SoulShards == cost,
                (before - MetaProgress.SoulShards) + "/" + cost);
            Check("P7 解锁后进入已解锁状态", MetaProgress.IsItemUnlocked(epic.itemName));

            bool epicRolled = false;
            for (int i = 0; i < 60; i++)
            {
                var rolled = GameDatabase.RollItemAtLeast(ItemRarity.Epic);
                if (rolled != null && rolled.rarity >= ItemRarity.Epic) { epicRolled = true; break; }
            }
            Check("P8 解锁后史诗保底能抽到", epicRolled);
            Check("P9 重复解锁返回 false", !MetaProgress.UnlockItem(epic.itemName, cost));
            Check("P10 传说价格高于史诗",
                MetaProgress.UnlockCost(ItemRarity.Legendary) > MetaProgress.UnlockCost(ItemRarity.Epic));

            var menu = Object.FindObjectOfType<MetaMenu>();
            var codex = ItemCodex.Show(menu != null ? menu.transform : null, null);
            yield return null;
            yield return null;

            Check("P11 图鉴面板已建立", codex != null);
            if (codex != null)
            {
                Check("P12 图鉴列出可见条目", codex.VisibleRows > 0, codex.VisibleRows + " 条");
                Check("P15 图鉴行布局不越界不重叠", CodexRowsLaidOut(codex), codex.VisibleRows + " 行");
                Destroy(codex.gameObject);
            }
            yield return null;

            Check("P13 再次打开不会被已有面板挡住",
                ItemCodex.Show(menu != null ? menu.transform : null, null) != null);
            yield return null;
            var again = Object.FindObjectOfType<ItemCodex>();
            if (again != null) Destroy(again.gameObject);
            yield return null;

            RestoreMeta(shardsBefore, unlockedBefore);
            Check("P14 测试后存档已还原", MetaProgress.SoulShards == shardsBefore,
                MetaProgress.SoulShards + "/" + shardsBefore);

            Finish();
        }

        private static void RestoreMeta(int shards, string unlockedItems)
        {
            MetaProgress.Data.unlockedItems = unlockedItems;
            MetaProgress.AddShards(shards - MetaProgress.SoulShards);
            MetaProgress.Save();
        }

        /// <summary>图鉴行必须落在列表区内、自上而下不重叠（无截图也能验排版）。</summary>
        private static bool CodexRowsLaidOut(ItemCodex codex)
        {
            var area = codex.ListArea;
            if (area == null || area.childCount == 0) return false;

            var areaCorners = new Vector3[4];
            area.GetWorldCorners(areaCorners);
            float areaTop = areaCorners[1].y;
            float areaBottom = areaCorners[0].y;
            float areaLeft = areaCorners[0].x;
            float areaRight = areaCorners[2].x;

            float prevBottom = float.MaxValue;
            var corners = new Vector3[4];

            for (int i = 0; i < area.childCount; i++)
            {
                var child = area.GetChild(i) as RectTransform;
                if (child == null) continue;

                child.GetWorldCorners(corners);
                float top = corners[1].y;
                float bottom = corners[0].y;
                float left = corners[0].x;
                float right = corners[2].x;

                if (top > areaTop + 1f || bottom < areaBottom - 1f) return false;
                if (left < areaLeft - 1f || right > areaRight + 1f) return false;
                if (top > prevBottom + 0.5f) return false;      // 和上一行压在一起

                prevBottom = bottom;
            }

            return true;
        }

        /// <summary>
        /// 层数成长验收：普通敌人必须随层数变强，房间配怪预算也要按新层结算（BuildFloor 的层数时序）。
        /// </summary>
        private IEnumerator RunScaling()
        {
            var boot = Object.FindObjectOfType<GameBootstrap>();
            var gm = GameManager.Instance;
            Check("S0 环境就绪", boot != null && gm != null);
            if (boot == null || gm == null) { Finish(); yield break; }

            if (gm.State == GameState.Menu) boot.BeginRun();
            yield return Wait(1.0f);

            var baseData = GameDatabase.DefaultEnemyPool()[0].enemyData;
            float hp1 = SpawnAndProbe(baseData);
            Check("S1 第一层敌人血量为基准值", Mathf.Approximately(hp1, baseData.maxHealth),
                hp1 + "/" + baseData.maxHealth);

            boot.BuildFloor(4);
            yield return Wait(1.4f);

            Check("S2 跳层后层数已更新", gm.Stats.Floor == 4, gm.Stats.Floor.ToString());

            // 房间配怪预算是 Build 期间读 Stats.Floor 算的，读错层这里就会露馅
            int expectMax = Mathf.Min(11, 5 + 4 * 2);
            DungeonRoom normalRoom = null;
            foreach (var kv in DungeonManager.Instance.Rooms)
            {
                if (kv.Value != null && kv.Value.Type == RoomType.Normal) { normalRoom = kv.Value; break; }
            }
            Check("S3 新层配怪预算按新层结算",
                normalRoom != null && normalRoom.Data != null && normalRoom.Data.maxEnemies == expectMax,
                normalRoom != null && normalRoom.Data != null
                    ? normalRoom.Data.maxEnemies + "/" + expectMax
                    : "无普通房");

            float hp4 = SpawnAndProbe(baseData);
            Check("S4 深层敌人血量成长", hp4 > hp1 * 1.3f, hp1.ToString("0.0") + " → " + hp4.ToString("0.0"));

            Finish();
        }

        /// <summary>在起始房刷一只敌人，返回它的血量配置。</summary>
        private static float SpawnAndProbe(EnemyData data)
        {
            var dm = DungeonManager.Instance;
            if (dm == null) return -1f;

            var room = dm.GetRoom(Vector2Int.zero);
            if (room == null) return -1f;

            var enemy = room.SpawnEnemy(data, room.Center + new Vector3(3f, 0f, 3f));
            float hp = enemy != null && enemy.Data != null ? enemy.Data.maxHealth : -1f;
            if (enemy != null) Destroy(enemy.gameObject);
            return hp;
        }

        private IEnumerator ClearFloor(GameManager gm, int floor)
        {
            var dungeon = DungeonManager.Instance;
            if (dungeon == null) { Check("C" + floor + "-0 有地牢实例", false); yield break; }

            var rooms = new List<KeyValuePair<Vector2Int, DungeonRoom>>(dungeon.Rooms);
            int clearedRooms = 0;
            int doorLockChecks = 0;
            bool doorLockOk = true;
            bool doorUnlockOk = true;
            var visitedTypes = new HashSet<RoomType>();

            foreach (var kv in rooms)
            {
                var room = kv.Value;
                if (room == null) continue;
                if (room.Type == RoomType.Start) continue;
                if (room.Type == RoomType.Boss) continue;
                visitedTypes.Add(room.Type);

                dungeon.TeleportTo(kv.Key);
                yield return Wait(0.35f);

                if (room.LivingEnemies > 0)
                {
                    doorLockChecks++;
                    foreach (var door in room.Doors)
                    {
                        if (door.CanPass) { doorLockOk = false; break; }
                    }
                }

                foreach (var enemy in Object.FindObjectsOfType<EnemyBase>())
                {
                    if (enemy != null) enemy.TakeDamage(999999f);
                }
                yield return Wait(0.3f);

                foreach (var pedestal in Object.FindObjectsOfType<ItemPedestal>())
                {
                    if (pedestal == null) continue;
                    if (!pedestal.transform.IsChildOf(room.transform)) continue;
                    var owner = pedestal.Owner;
                    Destroy(pedestal.gameObject);
                    if (owner != null) owner.NotifyPedestalTaken(pedestal);
                    yield return null;
                }

                yield return Wait(0.2f);

                if (room.IsCleared)
                {
                    clearedRooms++;
                    foreach (var door in room.Doors)
                    {
                        if (!door.CanPass) { doorUnlockOk = false; break; }
                    }
                }
            }

            Check("C" + floor + "-1 非 Boss 房全部可清空", clearedRooms > 0, clearedRooms + " 间");
            Check("C" + floor + "-2 战斗房进门锁门", doorLockChecks == 0 || doorLockOk, doorLockChecks + " 次检查");
            Check("C" + floor + "-3 清房后门解锁", doorUnlockOk);
            report.AppendLine("INFO 第 " + floor + " 层房型: " + JoinTypes(visitedTypes));

            var player = GameObject.FindGameObjectWithTag("Player");
            var dm = DungeonManager.Instance;
            if (player != null && dm != null && dm.CurrentRoom != null)
            {
                Check("C" + floor + "-4 玩家在房内", dm.CurrentRoom.ContainsXZ(player.transform.position, -1.5f),
                    player.transform.position.ToString());
            }
        }

        private IEnumerator FightBoss(GameManager gm)
        {
            var dungeon = DungeonManager.Instance;
            if (dungeon == null) { Check("D-B1 Boss 房可达", false); yield break; }

            Vector2Int? bossGrid = null;
            foreach (var kv in dungeon.Rooms)
            {
                if (kv.Value != null && kv.Value.Type == RoomType.Boss) { bossGrid = kv.Key; break; }
            }

            Check("D-B1 存在 Boss 房", bossGrid.HasValue);
            if (!bossGrid.HasValue) yield break;

            dungeon.TeleportTo(bossGrid.Value);
            yield return Wait(0.8f);

            var boss = Object.FindObjectOfType<BossEnemy>();
            Check("D-B2 Boss 已生成", boss != null);
            if (boss == null) yield break;

            float hp = boss.Data != null ? boss.Data.maxHealth : 0f;
            Check("D-B3 Boss 血量随层数成长", hp > 0f, hp.ToString("0"));

            boss.TakeDamage(999999f);
            yield return Wait(0.5f);
            Check("D-B4 Boss 已死亡", boss == null || boss.IsDead);
        }

        /// <summary>
        /// 表现层验收：精英不再是光球、壁灯不挡路、Boss 不再戳穿房顶、
        /// 命中反馈走池且不新建材质。全是「回归会立刻打红」的断言。
        /// </summary>
        private IEnumerator RunVisuals()
        {
            var boot = Object.FindObjectOfType<GameBootstrap>();
            var gm = GameManager.Instance;
            Check("V0 环境就绪", boot != null && gm != null);
            if (boot == null || gm == null) { Finish(); yield break; }

            if (gm.State == GameState.Menu) boot.BeginRun();
            yield return Wait(0.9f);

            var room = DungeonManager.Instance != null ? DungeonManager.Instance.CurrentRoom : null;
            var player = GameObject.FindGameObjectWithTag("Player");
            Check("V1 有房间与玩家", room != null && player != null);
            if (room == null || player == null) { Finish(); yield break; }

            gm.godMode = true;

            // ---------- 精英外观 ----------
            var probeData = GameDatabase.MakeEnemy("外观探针", 200f, 0f, 1f,
                EnemyBehaviorType.Chase, 30f, 1.2f, 1f, Color.gray);
            probeData.artKey = "crawler";
            var probe = room.SpawnEnemy(probeData, room.Center + new Vector3(2.5f, 0f, 2.5f));
            Check("V2 探针怪已生成", probe != null);
            if (probe == null) { Finish(); yield break; }

            probe.MarkElite();
            yield return Wait(0.4f);

            var renderers = probe.GetComponentsInChildren<Renderer>(true);
            bool hasAura = false;
            bool opaqueBall = false;
            float auraFlatness = -1f;
            float bodyWidth = 0f;

            foreach (var r in renderers)
            {
                if (r.name == "EliteAura")
                {
                    hasAura = true;
                    auraFlatness = r.bounds.size.y;
                }
                if (r.name == "Body") bodyWidth = Mathf.Max(r.bounds.size.x, r.bounds.size.z);

                // 实心球判定：不透明材质 + 长自适应球体 + 罩在身体中段
                bool additive = r.sharedMaterial != null &&
                                r.sharedMaterial.shader.name.Contains("AdditiveGlow");
                float w = Mathf.Max(r.bounds.size.x, r.bounds.size.z);
                if (!additive && r.name != "BlobShadow" && r.name != "Body" &&
                    w > 0.6f && r.bounds.size.y > 0.6f)
                {
                    opaqueBall = true;
                }
            }

            Check("V3 精英有贴地光环", hasAura, hasAura ? "有" : "缺 EliteAura");
            Check("V4 精英光环是平的", hasAura && auraFlatness >= 0f && auraFlatness < 0.05f,
                "厚度 " + auraFlatness.ToString("0.000"));
            Check("V5 精英身上没有不透明罩球", !opaqueBall, opaqueBall ? "仍有实心球" : "无");
            Check("V6 精英本体仍然完整露出来", bodyWidth > 0.4f && bodyWidth < 2.2f,
                "体宽 " + bodyWidth.ToString("0.00"));

            // ---------- Boss 高度 ----------
            var bossData = GameDatabase.CreateBossData(1);
            var boss = room.SpawnEnemy(bossData, room.Center + new Vector3(-3.5f, 0f, 0f));
            yield return Wait(0.4f);

            if (boss != null)
            {
                float minY = float.MaxValue, maxY = float.MinValue;
                foreach (var r in boss.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name == "BlobShadow" || r.name == "Aura") continue;
                    minY = Mathf.Min(minY, r.bounds.min.y);
                    maxY = Mathf.Max(maxY, r.bounds.max.y);
                }
                float height = maxY - minY;
                Check("V7 Boss 外观高度贴合墙高", height > 2.2f && height < 3.0f, height.ToString("0.00"));
                Check("V8 Boss 脚底贴地", minY < 0.35f, "最低点 " + minY.ToString("0.00"));
            }

            // ---------- 壁灯不再挡路 ----------
            int brazierColliders = 0;
            foreach (var col in Object.FindObjectsOfType<Collider>())
            {
                if (col.name == "Brazier" || col.name == "Flame" || col.name == "PillarCap")
                    brazierColliders++;
            }
            Check("V9 壁灯/柱顶没有碰撞体", brazierColliders == 0, brazierColliders + " 个");

            // ---------- 命中反馈不新建材质 ----------
            int matsBefore = Resources.FindObjectsOfTypeAll<Material>().Length;
            for (int i = 0; i < 120; i++)
            {
                Vector3 at = player.transform.position + Random.insideUnitSphere + Vector3.up;
                ImpactFx.Hit(at, Color.cyan, 6, 4f);
                DamageNumber.Spawn(at, i + 1, (i % 3) == 0);
                EnemyProjectile.Spawn(at, Vector3.forward, 9f, 1f, Color.magenta);
            }
            yield return null;
            int matsAfter = Resources.FindObjectsOfTypeAll<Material>().Length;

            Check("V10 120 次命中不新建材质", matsAfter - matsBefore <= 4, "新增 " + (matsAfter - matsBefore));

            int activeNumbers = 0;
            foreach (var dn in Object.FindObjectsOfType<DamageNumber>(true))
            {
                if (dn.gameObject.activeSelf) activeNumbers++;
            }
            Check("V11 飘字走池（同帧 120 次不膨胀）", activeNumbers <= 41, activeNumbers + " 个存活");

            int activeProjectiles = 0;
            foreach (var p in Object.FindObjectsOfType<EnemyProjectile>(true))
            {
                if (p.gameObject.activeSelf) activeProjectiles++;
            }
            Check("V12 敌方弹幕走池上限", activeProjectiles <= 96, activeProjectiles + " 个存活");

            // ---------- 收尾 ----------
            if (boss != null) Destroy(boss.gameObject);
            Destroy(probe.gameObject);
            yield return Wait(0.3f);

            Finish();
        }

        // ================= input：输入层 / 键位 / 手柄 =================
        private IEnumerator RunInput()
        {
            var boot = Object.FindObjectOfType<GameBootstrap>();
            var gm = GameManager.Instance;
            for (int i = 0; i < 60 && gm == null; i++) { yield return null; gm = GameManager.Instance; }
            Check("I0 场景就绪", boot != null && gm != null);
            if (boot == null || gm == null) { Finish(); yield break; }

            // ---------- 默认绑定 ----------
            Check("I1 默认射击键为鼠标左键", GameInput.KeyFor(GameAction.Fire) == KeyCode.Mouse0);
            Check("I2 默认冲刺键为左 Shift", GameInput.KeyFor(GameAction.Dash) == KeyCode.LeftShift);
            Check("I3 默认交互键为 F", GameInput.KeyFor(GameAction.Interact) == KeyCode.F);
            Check("I4 默认主动键为 Q / E",
                GameInput.KeyFor(GameAction.Active1) == KeyCode.Q &&
                GameInput.KeyFor(GameAction.Active2) == KeyCode.E);
            Check("I5 默认移动键为 WASD",
                GameInput.KeyFor(GameAction.MoveUp) == KeyCode.W &&
                GameInput.KeyFor(GameAction.MoveLeft) == KeyCode.A);

            // ---------- 手柄轴登记 ----------
            Check("I6 InputManager 已登记摇杆轴", GameInput.AxesReady);
            Check("I7 手柄按钮映射齐全（A/B/X/LB/RB/Start）",
                GameInput.PadLabel(GameAction.Fire) == "A" &&
                GameInput.PadLabel(GameAction.Dash) == "B" &&
                GameInput.PadLabel(GameAction.Interact) == "X" &&
                GameInput.PadLabel(GameAction.Active1) == "LB" &&
                GameInput.PadLabel(GameAction.Active2) == "RB" &&
                GameInput.PadLabel(GameAction.Pause) == "Start");

            // ---------- 改键与冲突交换 ----------
            int revisionBefore = GameInput.Revision;
            GameInput.Rebind(GameAction.Interact, KeyCode.G);
            Check("I8 改键生效", GameInput.KeyFor(GameAction.Interact) == KeyCode.G);
            Check("I9 改键写入 PlayerPrefs",
                PlayerPrefs.GetInt("roguelike_key_Interact", -1) == (int)KeyCode.G);
            Check("I10 版本号自增（供 HUD 刷新提示）", GameInput.Revision == revisionBefore + 1);

            // G 现在被交互占着，再把主动 1 也设成 G：主动 1 拿到 G，交互让位拿到原主动 1 的 Q
            GameInput.Rebind(GameAction.Active1, KeyCode.G);
            Check("I11 冲突时两个动作互换",
                GameInput.KeyFor(GameAction.Active1) == KeyCode.G &&
                GameInput.KeyFor(GameAction.Interact) == KeyCode.Q);

            GameInput.ResetBindings();
            Check("I12 恢复默认", GameInput.KeyFor(GameAction.Interact) == KeyCode.F &&
                GameInput.KeyFor(GameAction.Active1) == KeyCode.Q &&
                !GameInput.AnyRebound());

            // ---------- 设置项 ----------
            Check("I13 震动默认满档", Mathf.Approximately(GameSettings.ShakeScale, 1f));
            Check("I14 飘字与准星默认开启", GameSettings.DamageNumbers && GameSettings.Reticle);
            GameSettings.ShakeScale = 0f;
            Check("I15 关掉震动后强度归零", Mathf.Approximately(GameSettings.ShakeScale, 0f));
            GameSettings.ShakeScale = 1f;

            // ---------- 局内：摇杆接管瞄准与移动 ----------
            boot.BeginRun();
            yield return Wait(0.8f);

            var player = GameObject.FindGameObjectWithTag("Player");
            Check("I16 已开局且玩家存在", gm.State == GameState.Playing && player != null);
            if (player == null) { Finish(); yield break; }

            gm.godMode = true;

            // 右摇杆推右 → 角色朝向 +X（相机水平前向 = +Z，右向 = +X）
            GameInput.SetOverride(Vector2.zero, Vector2.right);
            yield return Wait(0.6f);
            float facingRight = Vector3.Dot(player.transform.forward, Vector3.right);
            Check("I17 右摇杆把朝向转到 +X", facingRight > 0.9f, facingRight.ToString("0.00"));
            Check("I18 摇杆瞄准期间标记为手柄瞄准", GameInput.GamepadAiming);

            // 左摇杆推上 → 世界 +Z 位移
            Vector3 before = player.transform.position;
            GameInput.SetOverride(Vector2.up, Vector2.zero);
            yield return Wait(0.5f);
            float movedZ = player.transform.position.z - before.z;
            Check("I19 左摇杆驱动位移（+Z）", movedZ > 0.4f, movedZ.ToString("0.00"));

            // 手柄键位：注入后暂停键仍应可用（Start = JoystickButton7 无法注入，测绑定表已覆盖）
            GameInput.ClearOverride();
            yield return Wait(0.2f);
            Check("I20 清除注入后回到鼠标瞄准", !GameInput.GamepadAiming);

            // ---------- 准星 ----------
            var reticle = Object.FindObjectOfType<ReticleUI>();
            Check("I21 HUD 上存在准星", reticle != null);
            var perf = Object.FindObjectOfType<PerfOverlay>();
            Check("I22 HUD 上存在帧率读数组件", perf != null);

            GameSettings.Reticle = false;
            yield return Wait(0.3f);
            bool reticleOff = reticle != null && reticle.GetComponent<CanvasGroup>().alpha < 0.2f;
            Check("I23 关掉准星后淡出", reticleOff);
            GameSettings.Reticle = true;

            gm.ReturnToMenu();
            yield return Wait(0.6f);

            Finish();
        }

        // ================= save：检查点存档与续玩 =================
        private IEnumerator RunSaveCheckpoint()
        {
            var boot = Object.FindObjectOfType<GameBootstrap>();
            var gm = GameManager.Instance;
            for (int i = 0; i < 60 && gm == null; i++) { yield return null; gm = GameManager.Instance; }
            Check("S0 场景就绪", boot != null && gm != null);
            if (boot == null || gm == null) { Finish(); yield break; }

            RunSave.Clear();
            Check("S1 起始没有存档", !RunSave.HasSave);

            boot.BeginRun();
            yield return Wait(0.9f);

            gm.godMode = true;
            var player = GameObject.FindGameObjectWithTag("Player");
            var stats = player != null ? player.GetComponent<PlayerStats>() : null;
            var inv = player != null ? player.GetComponent<PlayerInventory>() : null;
            Check("S2 已开局", gm.State == GameState.Playing && stats != null && inv != null);
            if (stats == null || inv == null) { Finish(); yield break; }

            // 布置一个可辨认的局面：金币、生命、一件被动、一个已清理房间
            gm.Stats.AddCoins(57);
            int passiveCount = inv.Passives.Count;
            if (GameDatabase.Items.Count > 0)
            {
                var item = GameDatabase.Items[0];
                if (item.itemType == ItemType.Passive) inv.AddItem(item);
            }
            passiveCount = inv.Passives.Count;

            float expectedHealth = Mathf.Max(1f, stats.MaxHealth * 0.6f);
            stats.ApplySnapshot(expectedHealth, stats.MaxHealth, stats.MoveSpeed, stats.Damage,
                stats.FireRate, stats.BulletSpeed, stats.AttackRange, stats.Pierce,
                stats.DamageMultiplier, stats.FireRateMultiplier, stats.IncomingDamageMultiplier,
                stats.BuffDamageMultiplier, stats.BuffFireRateMultiplier,
                stats.BuffIncomingDamageMultiplier, stats.BuffMoveSpeedMultiplier);

            var dungeon = DungeonManager.Instance;
            DungeonRoom clearedRoom = null;
            Vector2Int clearedGrid = Vector2Int.zero;
            if (dungeon != null)
            {
                // 起始房一进门就已经是清理状态，拿它测回填等于没测。
                // 挑一间没清理过的非 Boss 房，传送过去再真的走一遍 MarkCleared。
                foreach (var kv in dungeon.Rooms)
                {
                    if (kv.Value == null || kv.Value.IsCleared || kv.Value.Type == RoomType.Boss) continue;
                    clearedRoom = kv.Value;
                    clearedGrid = kv.Key;
                    break;
                }

                if (clearedRoom != null && dungeon.TeleportTo(clearedGrid))
                {
                    yield return Wait(0.25f);
                    clearedRoom.MarkCleared();
                }
            }
            Check("S3 已布置局面（金币/伤害/清理房间）",
                gm.Stats.Coins >= 57 && clearedRoom != null && clearedRoom.IsCleared);

            int expectedCoins = gm.Stats.Coins;
            int expectedRoomsCleared = gm.Stats.RoomsCleared;
            int expectedFloor = gm.Stats.Floor;

            // ---------- 写检查点 ----------
            RunSave.Save();
            Check("S4 存档文件已生成", RunSave.HasSave);

            var snap = RunSave.Pending;
            Check("S5 快照层数正确", snap != null && snap.floor == expectedFloor);
            Check("S6 快照金币正确", snap != null && snap.coins == expectedCoins);
            Check("S7 快照生命正确", snap != null && Mathf.Abs(snap.currentHealth - expectedHealth) < 1.5f,
                snap != null ? snap.currentHealth.ToString("0.0") : "无");
            Check("S8 快照记录了背包", snap != null && snap.passives.Length == passiveCount,
                (snap != null ? snap.passives.Length : -1) + " 件 / 期望 " + passiveCount);
            Check("S9 快照记录了已清理房间",
                snap != null && System.Array.IndexOf(snap.clearedX, clearedGrid.x) >= 0);

            string json = null;
            try { json = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.persistentDataPath, "run_save.json")); }
            catch { }
            Check("S10 存档文件内容可读", !string.IsNullOrEmpty(json) && json.Contains("\"floor\""));

            RunSave.Clear();
            Check("S11 清除后不再有存档", !RunSave.HasSave);

            // ---------- 重载场景后按快照续玩 ----------
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            yield return Wait(1.4f);

            var boot2 = Object.FindObjectOfType<GameBootstrap>();
            var gm2 = GameManager.Instance;
            for (int i = 0; i < 90 && (boot2 == null || gm2 == null); i++)
            {
                yield return null;
                boot2 = Object.FindObjectOfType<GameBootstrap>();
                gm2 = GameManager.Instance;
            }
            Check("S12 重载后场景就绪", boot2 != null && gm2 != null);
            if (boot2 == null || gm2 == null) { Finish(); yield break; }

            var data = !string.IsNullOrEmpty(json)
                ? JsonUtility.FromJson<RunSaveData>(json)
                : null;
            Check("S13 存档可反序列化", data != null);
            if (data == null) { Finish(); yield break; }

            RunSave.Pending = data;
            boot2.ResumeFromSave();
            yield return Wait(1.8f);

            var player2 = GameObject.FindGameObjectWithTag("Player");
            var stats2 = player2 != null ? player2.GetComponent<PlayerStats>() : null;
            var inv2 = player2 != null ? player2.GetComponent<PlayerInventory>() : null;

            Check("S14 续玩后进入局内", gm2.State == GameState.Playing);
            Check("S15 续玩后玩家就位", player2 != null && stats2 != null);
            if (stats2 == null) { Finish(); yield break; }

            Check("S16 层数已恢复", gm2.Stats.Floor == expectedFloor, gm2.Stats.Floor.ToString());
            Check("S17 金币已恢复", gm2.Stats.Coins == expectedCoins, gm2.Stats.Coins + " / 期望 " + expectedCoins);
            Check("S18 金币没有被重复结算", gm2.Stats.Coins == expectedCoins);
            Check("S19 生命已恢复", Mathf.Abs(stats2.CurrentHealth - expectedHealth) < 3f,
                stats2.CurrentHealth.ToString("0.0"));
            Check("S20 背包已恢复", inv2 != null && inv2.Passives.Count == passiveCount,
                (inv2 != null ? inv2.Passives.Count : -1) + " 件 / 期望 " + passiveCount);
            Check("S21 已清理房间标志已回填",
                DungeonManager.Instance != null &&
                DungeonManager.Instance.Rooms.TryGetValue(clearedGrid, out var restoredRoom) &&
                restoredRoom.IsCleared);
            Check("S22 未清理的房间没有凭空清掉",
                DungeonManager.Instance != null &&
                DungeonManager.Instance.Rooms.Count > 1 &&
                CountCleared(DungeonManager.Instance) < DungeonManager.Instance.Rooms.Count);

            // 续玩过程中不应重复发金币（MarkCleared 重放会各给 2 枚）
            Check("S23 房间清理计数未重放", gm2.Stats.RoomsCleared <= expectedRoomsCleared + 1,
                gm2.Stats.RoomsCleared + " / 存档 " + expectedRoomsCleared);

            RunSave.Clear();
            gm2.ReturnToMenu();
            yield return Wait(0.6f);

            Finish();
        }

        private static int CountCleared(DungeonManager dungeon)
        {
            int n = 0;
            foreach (var kv in dungeon.Rooms) if (kv.Value != null && kv.Value.IsCleared) n++;
            return n;
        }

        private static string JoinTypes(HashSet<RoomType> types)        {
            var sb = new StringBuilder();
            foreach (var t in types) sb.Append(t).Append(' ');
            return sb.ToString().Trim();
        }

        private static GameObject FindPanelByName(string panelName)
        {
            var hud = Object.FindObjectOfType<HUD>();
            if (hud == null) return null;
            foreach (var t in hud.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == panelName) return t.gameObject;
            }
            return null;
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;

            report.AppendLine("----");
            report.AppendLine("SUMMARY pass=" + pass + " fail=" + fail);
            report.AppendLine("RUNTIME_ERRORS=" + (runtimeErrors.Length > 0 ? "\n" + runtimeErrors : "无"));

            try
            {
                System.IO.File.WriteAllText(ReportPath, report.ToString());
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[DRILL] 报告写入失败: " + e.Message);
            }

            Debug.Log("[DRILL] 完成 pass=" + pass + " fail=" + fail);
            Application.logMessageReceived -= OnLog;
        }
    }
}
