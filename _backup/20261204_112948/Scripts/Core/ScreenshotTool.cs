using System.Collections;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 运行时截图工具（编辑器 / 发布版都可用），便于自动生成展示素材。
    /// </summary>
    public class ScreenshotTool : MonoBehaviour
    {
        public static IEnumerator Capture(string fileName, int superSize = 2)
        {
            yield return new WaitForEndOfFrame();

            string dir = Application.dataPath + "/Screenshots";
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);

            string path = $"{dir}/{fileName}.png";
            ScreenCapture.CaptureScreenshot(path, superSize);
            Debug.Log($"截图已保存：{path}");
        }
    }
}
