# 第三方素材与代码授权说明

本仓库为求职作品集 Demo，工程本体（脚本、场景、编辑器工具、文档）由作者编写。
下面是工程内**非自制**部分的来源与授权，逐项列清，避免任何含糊。

## 1. 字体 — Noto Sans SC（思源黑体）

- 文件：`Assets/Resources/Fonts/NotoSansSC-Regular.otf`、`NotoSansSC-Bold.otf`
- 授权：**SIL Open Font License 1.1**，许可证全文随包放在 `Assets/Resources/Fonts/OFL.txt`
- 允许免费商用、嵌入、再分发；保留 OFL 全文即可。
- 用途：全界面中文，避免系统字体缺字变方块。

## 2. 方块角色模型与动画 — Vuena free low-poly characters

- 来源：`Vuena/free-low-poly-characters-cc0`
- 文件：`Assets/ArtSource/Characters/*.glb`、`Assets/ArtSource/GeneratedClips/**`
- 授权：**CC0 1.0 Universal（公共领域）**，许可证全文见 `Assets/ArtSource/Characters/LICENSE-CC0.txt`
- 无需署名，可商用、可修改、可再分发。玩家、9 种敌人、Boss 的模型与 idle / walk / run / death 动画来自这里。

## 3. MCP for Unity（`Packages/com.coplaydev.unity-mcp`）

- 来源：<https://github.com/CoplayDev/unity-mcp>
- 授权：**MIT**
- 之所以把整个包**内置进 `Packages/`**（而不是写本地绝对路径），是为了别人 clone 下来直接能开：装包路径不依赖作者机器上的目录结构。
- 它只在编辑器里起作用（让 AI 客户端连进 Unity），**不参与运行时**，删掉也能正常 Build。

## 4. Unity 官方包

`Packages/manifest.json` 里的 `com.unity.*` 全部是 Unity 官方包（uGUI、TextMesh Pro、Timeline、glTFast 等），
按 **Unity Companion License** 随编辑器分发。

## 5. 截图

`Assets/Screenshots/**`、`Docs/fix-shots/**` 都是本工程运行时的实机截图，随工程一并公开。

## 6. 音效与音乐

全部由 `Assets/Scripts/Core/Sfx.cs` / `Music.cs` / `MusicPlayer.cs` 在运行时**程序化合成**（正弦、方波、噪声 + 包络），不含任何外部音频文件，因此没有第三方音频授权问题。

## 7. 占位美术

道具、地刺、祭坛、房间地板与墙体仍是代码生成的方块/几何体（`VisualFactory` + `RoomBuilder`），自制。

---

工程本体未附 OSI 许可证。如果你要拿其中的代码做二次开发，默认按「保留出处即可使用」理解；
需要正式许可的话开 Issue 说明用途。
