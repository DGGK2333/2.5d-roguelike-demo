using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 帧时间 / GC 探针（开发用）。压力场景下采样，给性能回归留可比数字。
    /// 用法：PerfProbe.Run("hit" | "fight", 4f) —— 采样结束后写入 Assets/_PerfReport.txt。
    /// </summary>
    public class PerfProbe : MonoBehaviour
    {
        private const string ReportPath = "Assets/_PerfReport.txt";

        private static readonly List<float> frames = new List<float>(4096);

        /// <summary>采样窗口内启动的 GC 次数与分配量。</summary>
        private static long gcCollections;
        private static long allocatedAtStart;
        private static int materialsAtStart;

        public static PerfProbe Run(string scenario, float seconds)
        {
            var go = new GameObject("~PerfProbe");
            DontDestroyOnLoad(go);
            var probe = go.AddComponent<PerfProbe>();
            probe.StartCoroutine(probe.Measure(scenario, seconds));
            return probe;
        }

        private IEnumerator Measure(string scenario, float seconds)
        {
            yield return null;

            // 预热，避开首批实例化的抖动
            yield return new WaitForSecondsRealtime(0.5f);

            frames.Clear();
            gcCollections = 0;
            allocatedAtStart = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            materialsAtStart = CountMaterials();

            int gc0 = System.GC.CollectionCount(0) + System.GC.CollectionCount(1) + System.GC.CollectionCount(2);
            float end = Time.realtimeSinceStartup + seconds;

            if (scenario == "hit") StartCoroutine(SpamHits(seconds));
            else if (scenario == "fight") StartCoroutine(SpamFight(seconds));

            while (Time.realtimeSinceStartup < end)
            {
                frames.Add(Time.unscaledDeltaTime * 1000f);
                yield return null;
            }

            int gc1 = System.GC.CollectionCount(0) + System.GC.CollectionCount(1) + System.GC.CollectionCount(2);
            gcCollections = gc1 - gc0;

            frames.Sort();
            var sb = new StringBuilder();
            sb.AppendLine("# PerfProbe scenario=" + scenario + " seconds=" + seconds.ToString("0.0"));
            sb.AppendLine("frames=" + frames.Count);
            sb.AppendLine("p50_ms=" + Pct(50).ToString("0.00"));
            sb.AppendLine("p95_ms=" + Pct(95).ToString("0.00"));
            sb.AppendLine("max_ms=" + Pct(100).ToString("0.00"));
            sb.AppendLine("gc_collections=" + gcCollections);
            sb.AppendLine("gc_alloc_kb=" + ((UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - allocatedAtStart) / 1024L));
            sb.AppendLine("materials_delta=" + (CountMaterials() - materialsAtStart));
            sb.AppendLine("materials_total=" + CountMaterials());
            sb.AppendLine("particles_total=" + Object.FindObjectsOfType<ParticleSystem>(true).Length);
            sb.AppendLine("objects_total=" + Object.FindObjectsOfType<GameObject>(true).Length);

            string body = sb.ToString();
            System.IO.File.WriteAllText(ReportPath, body);
            Debug.Log("[PERF] " + body.Replace("\r\n", " | "));
            Destroy(gameObject);
        }

        private static float Pct(float p)
        {
            if (frames.Count == 0) return 0f;
            int i = Mathf.Clamp(Mathf.RoundToInt((p / 100f) * (frames.Count - 1)), 0, frames.Count - 1);
            return frames[i];
        }

        private static int CountMaterials()
        {
            // 连隐藏/未激活/已卸载对象一起算，才能看出「每次命中新建材质」这类泄漏
            return Resources.FindObjectsOfTypeAll<Material>().Length;
        }

        /// <summary>纯命中特效压力：全部命中反馈路径跑一遍（火星、飘字、闪白、暴击）。</summary>
        private IEnumerator SpamHits(float seconds)
        {
            var player = GameUtils.Player;
            float end = Time.realtimeSinceStartup + seconds;
            int i = 0;
            while (Time.realtimeSinceStartup < end)
            {
                Vector3 at = (player != null ? player.transform.position : Vector3.zero) + Random.insideUnitSphere * 1.5f + Vector3.up * 0.9f;
                bool crit = (i++ % 3) == 0;
                ImpactFx.Hit(at, Color.cyan, crit ? 16 : 7, crit ? 7f : 4f);
                if (crit)
                {
                    ImpactFx.Burst(at, Color.yellow, 16, 7f);
                    DamageNumber.Spawn(at + Vector3.up * 0.4f, Random.Range(5f, 40f), true);
                }
                else
                {
                    DamageNumber.Spawn(at, Random.Range(1f, 9f), false);
                    VisualFactory.CreateGlow(Color.white, null, 0.5f).transform.position = at;
                }

                // 每帧 2 次命中：约等于弹幕实战的峰值
                if (i % 2 == 0) yield return null;
            }
        }

        private IEnumerator SpamFight(float seconds)
        {
            var room = Object.FindObjectOfType<DungeonRoom>();
            var player = GameUtils.Player;
            float end = Time.realtimeSinceStartup + seconds;
            int i = 0;

            while (Time.realtimeSinceStartup < end)
            {
                if (player != null)
                {
                    Vector3 origin = player.transform.position + Vector3.up * 0.6f;
                    for (int k = 0; k < 3; k++)
                    {
                        EnemyProjectile.Spawn(origin, Random.onUnitSphere, 9f, 4f, Color.magenta);
                    }
                }
                if (room != null && (i++ % 30) == 0)
                {
                    var data = GameDatabase.MakeEnemy("压力虫", 30f, 2f, 3f, EnemyBehaviorType.Chase, 20f, 1.2f, 1f, Color.gray);
                    room.SpawnEnemy(data, room.Center + Random.insideUnitSphere * 6f + Vector3.up);
                }
                yield return null;
            }
        }
    }
}
