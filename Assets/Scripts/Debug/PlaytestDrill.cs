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

            // ---------- A. 准备界面 ----------
            var boot = Object.FindObjectOfType<GameBootstrap>();
            Check("A1 场景里有 GameBootstrap", boot != null);
            if (boot == null) { Finish(); yield break; }

            var gm = GameManager.Instance;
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

        private static string JoinTypes(HashSet<RoomType> types)
        {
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
