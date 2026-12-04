using UnityEditor;
using UnityEngine;

namespace RoguelikeGame.EditorTools
{
    /// <summary>
    /// 让 MCP 桥在编辑器启动时自动连接。
    ///
    /// MCP for Unity 的自动启动依赖 EditorPrefs 里的 MCPForUnity.AutoStartOnLoad（默认关闭）。
    /// 关掉时，编辑器重启后桥不会自己连上，只能手动打开 MCP 窗口点连接。
    /// 这里把它打开；命令行也可用 -executeMethod RoguelikeGame.EditorTools.McpBridgePrefs.Enable
    /// </summary>
    public static class McpBridgePrefs
    {
        private const string AutoStartKey = "MCPForUnity.AutoStartOnLoad";
        private const string HttpTransportKey = "MCPForUnity.UseHttpTransport";

        [MenuItem("Roguelike/工具/开启 MCP 自动连接", false, 40)]
        public static void Enable()
        {
            EditorPrefs.SetBool(AutoStartKey, true);
            EditorPrefs.SetBool(HttpTransportKey, true);
            Debug.Log("[MCP] 已开启启动时自动连接（AutoStartOnLoad=true）。下次域重载后生效。");
        }

        [MenuItem("Roguelike/工具/关闭 MCP 自动连接", false, 41)]
        public static void Disable()
        {
            EditorPrefs.SetBool(AutoStartKey, false);
            Debug.Log("[MCP] 已关闭启动时自动连接。");
        }

        [MenuItem("Roguelike/工具/查看 MCP 连接设置", false, 42)]
        public static void Print()
        {
            Debug.Log("[MCP] AutoStartOnLoad=" + EditorPrefs.GetBool(AutoStartKey, false) +
                      "，UseHttpTransport=" + EditorPrefs.GetBool(HttpTransportKey, true));
        }
    }
}
