using System;
using System.Collections;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 自动巡演：命令行带 -autoplay 时启用（用于无输入的冒烟测试与展示图生成）。
    /// 跳过准备界面直接开局，按时间点截图，最后自动退出。
    /// 正常启动完全不受影响。
    /// </summary>
    public class AutoTour : MonoBehaviour
    {
        private const string Flag = "-autoplay";

        public static bool Enabled
        {
            get
            {
                foreach (var arg in Environment.GetCommandLineArgs())
                    if (arg == Flag) return true;
                return false;
            }
        }

        private GameBootstrap bootstrap;

        public static void Attach(GameBootstrap owner, Transform parent)
        {
            if (!Enabled) return;

            var go = new GameObject("AutoTour");
            go.transform.SetParent(parent, false);
            var tour = go.AddComponent<AutoTour>();
            tour.bootstrap = owner;
            tour.StartCoroutine(tour.Run());
            Debug.Log("[Tour] 自动巡演已启用");
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(0.8f);

            yield return Shot("tour_menu");

            // 直接开局（跳过准备界面）
            bootstrap.BeginRun();
            Debug.Log("[Tour] 已开局");

            yield return new WaitForSeconds(1.2f);
            yield return Shot("tour_start");

            // 等第一间房的敌人活动开
            yield return new WaitForSeconds(2.0f);
            yield return Shot("tour_room");

            // 注入几件道具，让 HUD 被动列表与主动槽有内容
            InjectItems();
            yield return new WaitForSeconds(0.6f);
            yield return Shot("tour_hud");

            // 清场推进，看看后续内容
            KillRoom();
            yield return new WaitForSeconds(0.8f);
            yield return Shot("tour_cleared");

            // 跳两层看主题变化
            JumpFloor(2);
            yield return new WaitForSeconds(1.4f);
            yield return Shot("tour_floor2");

            JumpFloor(3);
            yield return new WaitForSeconds(1.4f);
            yield return Shot("tour_floor3");

            // 直接进 Boss 房
            GoBoss();
            yield return new WaitForSeconds(2.0f);
            yield return Shot("tour_boss");

            Debug.Log("[Tour] 完成，准备退出");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();

            string dir = Application.dataPath + "/TourShots";
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);

            string path = $"{dir}/{name}.png";
            ScreenCapture.CaptureScreenshot(path, 1);
            Debug.Log($"[Tour] 截图 {path}");
            yield return null;
        }

        private void InjectItems()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;

            var inv = player.GetComponent<PlayerInventory>();
            if (inv == null) return;

            for (int i = 0; i < 4; i++)
            {
                var item = GameDatabase.RollItem(i * 6f);
                if (item != null) inv.AddItem(item);
            }
        }

        private void KillRoom()
        {
            foreach (var e in UnityEngine.Object.FindObjectsOfType<EnemyBase>())
                e.TakeDamage(99999f);
        }

        private void JumpFloor(int floor)
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.Stats.Floor = floor;
            bootstrap.BuildFloor(floor);
        }

        private void GoBoss()
        {
            var rooms = DungeonManager.Instance;
            if (rooms == null) return;

            foreach (var kv in rooms.Rooms)
            {
                if (kv.Value.Type == RoomType.Boss)
                {
                    rooms.TeleportTo(kv.Key);
                    return;
                }
            }
        }
    }
}

// nudge
