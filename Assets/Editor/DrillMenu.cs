using UnityEditor;
using UnityEngine;
using RoguelikeGame.Core;

namespace RoguelikeGame.EditorTools
{
    /// <summary>
    /// 验收与性能探针的编辑器入口。
    /// README 里写的是「从外部调用 PlaytestDrill.StartDrill(mode)」——
    /// 没有入口就只能靠临时脚本，跑不动也复现不了。这里补齐。
    /// </summary>
    public static class DrillMenu
    {
        private const string Root = "Roguelike/调试/验收/";

        [MenuItem(Root + "full（完整流程 35 项）", false, 30)]
        public static void RunFull() => Start("full");

        [MenuItem(Root + "death（死亡结算 4 项）", false, 31)]
        public static void RunDeath() => Start("death");

        [MenuItem(Root + "actives（角色主动 26 项）", false, 32)]
        public static void RunActives() => Start("actives");

        [MenuItem(Root + "codex（图鉴与解锁 16 项）", false, 33)]
        public static void RunCodex() => Start("codex");

        [MenuItem(Root + "scaling（层数成长 5 项）", false, 34)]
        public static void RunScaling() => Start("scaling");

        [MenuItem(Root + "visuals（画面与材质 13 项）", false, 35)]
        public static void RunVisuals() => Start("visuals");

        [MenuItem(Root + "input（输入与键位 23 项）", false, 36)]
        public static void RunInput() => Start("input");

        [MenuItem(Root + "save（检查点与续玩 23 项）", false, 37)]
        public static void RunSave() => Start("save");

        private static void Start(string mode)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DRILL] 先进 Play 模式再跑验收");
                return;
            }
            PlaytestDrill.StartDrill(mode);
        }

        [MenuItem("Roguelike/调试/性能探针 fight 8s", false, 50)]
        public static void PerfFight() => Perf("fight");

        [MenuItem("Roguelike/调试/性能探针 hit 8s", false, 51)]
        public static void PerfHit() => Perf("hit");

        private static void Perf(string scenario)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[PERF] 先进 Play 模式再跑性能探针");
                return;
            }
            PerfProbe.Run(scenario, 8f);
        }
    }
}
