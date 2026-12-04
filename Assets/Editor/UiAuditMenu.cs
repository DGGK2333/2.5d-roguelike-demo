using UnityEditor;
using UnityEngine;
using RoguelikeGame.Core;

namespace RoguelikeGame.EditorTools
{
    /// <summary>
    /// UI 审计的编辑器入口。CodeDom 执行器看不到项目程序集，所以走菜单项最稳。
    /// </summary>
    public static class UiAuditMenu
    {
        [MenuItem("Roguelike/调试/UI 审计（准备界面 + 局内）", false, 20)]
        public static void AuditAll()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[UIAUDIT] 需要先进 Play 模式");
                return;
            }
            UiAudit.RunFull();
        }

        [MenuItem("Roguelike/调试/UI 审计（只量当前画面）", false, 21)]
        public static void AuditHere()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[UIAUDIT] 需要先进 Play 模式");
                return;
            }
            UiAudit.RunHere("current");
        }
    }
}
