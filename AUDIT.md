# 2.5D 肉鸽 Demo — 缺陷审计与完成度提升记录

审计时间：2026-12-04
工程：`C:/Users/Administrator/2.5d肉鸽demo`（Unity 2022.3.62f3c1，内置渲染管线，Windows Standalone）
方式：MCP 连入编辑器 → 读全部玩法代码 → 跑工程自带的自动试玩 drill 复现 → 改 → 再跑 drill 验证。

## 结论

工程原本的「主流程」是通的（准备界面 → 逐房清怪 → Boss → 晋级 → 通关/死亡 → 结算 → 重开），
原有 drill 全绿。真正的问题集中在**内容被锁死**和**若干静默失效的表现层**上，而不是崩溃类 bug。
本次修掉 8 类问题，并补了 2 个验收 drill（`codex` / `scaling`），把「修了什么」变成可重复验证的断言。

修复后 drill 结果（`Assets/_PlaytestReport.txt` 为最后一次运行记录）：

| drill | 结果 | 覆盖 |
| --- | --- | --- |
| `full` | 35 / 35，RUNTIME_ERRORS=无 | 准备界面 → 两层逐房 → Boss → 通关 → 重开 |
| `codex` | 16 / 16 | 道具解锁门禁、扣费、进池、图鉴排版、存档还原 |
| `scaling` | 5 / 5 | 层数时序、配怪预算、敌人成长 |
| `death` | 4 / 4 | 死亡状态机与结算 |
| `actives` | 26 / 26 | 5 个角色的专属主动、冷却、资源拒绝、增益乘区 |

---

## 1. 阻断性：22 件非普通道具永远拿不到（已修）

**现象**：`GameDatabase.RollItem()` 只从「已解锁」道具里抽，`MetaProgress.IsItemUnlocked()` 默认只放行
`Common`。但 `MetaProgress.UnlockItem()` / `UnlockCost()` 写好了却**没有任何 UI 入口**（全工程只有定义、
没有调用）。结果是：

- 全部 Rare / Epic / Legendary 被动、4 个主动道具（爆破囊、时间沙漏、闪现石、弹幕风暴）、浓缩血瓶都锁死；
- 祭坛（要求 Epic）、诅咒房（Uncommon+）、赌徒房（Rare/Epic）、限时讨伐奖励（Uncommon）的稀有度保底
  因为候选池为空而**静默退化**成普通道具 —— 房间宣传的奖励与实际给的东西不一致。

**修法**：新增 `Assets/Scripts/UI/ItemCodex.cs`（道具图鉴，魂晶解锁，6 行/页 + 翻页 + 已解锁计数），
在准备界面加「道具图鉴」按钮；`MetaProgress` 补 `UnlockableItemCount` / `UnlockedItemCount` 并显示进度。

**验证**：`codex` drill —— 未解锁时 `RollItemAtLeast(Epic)` 只返回 Common（P4）；解锁后扣费 45（P6）
并立刻能抽到 Epic（P8）；重复解锁返回 false（P9）；图鉴行不越界不重叠（P15）。

## 2. 正确性：跳层时房间配怪按旧层结算（已修）

`GameBootstrap.RebuildFloor()` 先 `dungeon.Build(floor)` 再 `Stats.Floor = floor`，而
`DungeonRoom` 的配怪预算（`DungeonManager.BuildRoomData`）在 Build 期间读 `Stats.Floor`。
调试跳层、巡演截图、日后加传送/存档跳层都会按上一层算怪量和预算。

**修法**：把层数赋值提前到 Build 之前。
**验证**：`scaling` drill S3 —— 第 4 层普通房 `maxEnemies` 必须是 11（第 1 层的公式给 7）。

## 3. 正确性：普通敌人完全不随层数变强（已补）

原来只有「数量」随层数增长（3+floor 起步）和 Boss 有 1+0.6×(floor-1) 的成长；
第 6 层的杂兵血量和第 1 层一模一样，深层的压迫感全靠堆数量。

**修法**：`DungeonRoom.ScaleForFloor()` —— 每层按 `+22% 血 / +13% 伤害 / +4% 移速 / 金币加成`
克隆敌人数据（缓存副本，改的是 clone 不动原始 ScriptableObject；Boss 不参与）。
**验证**：`scaling` S1 / S4 —— 同一敌人 22.0 → 36.5（第 4 层）。

## 4. 表现层：Boss 出招预警与狂暴变色从来没生效（已修）

`BossEnemy.Telegraph()` 取 `transform.Find("Visual").GetComponent<Renderer>()`，而 `Visual` 只是容器，
渲染体在模型/占位块的子级 —— 拿不到就 `yield break`，于是**所有 Boss 出招前没有任何闪光预警**；
`EnterPhaseTwo()` 的 `SetColor(gameObject)` 同理无效，狂暴只剩一条 Toast。
`TrapSpike` 的地刺「预警橙 / 激活红」也是同一类失效。

**修法**：`VisualFactory` 新增 `Tint()`（遍历子级渲染体）与 `FirstRenderer()`；三处改用 `Tint`。

## 5. 性能/泄漏：改色即新建材质（已修）

`VisualFactory.SetColor()` 每次调用 `new Material(...)` 并替换 `sharedMaterial`。
子弹每次暴击变色、地刺每帧变色都在制造永不回收的材质实例。

**修法**：`SetColor` / `Tint` 改走 `MaterialPropertyBlock`（同时写 `_Color` 与 `_BaseColor`，兼容 Standard / URP Lit），
零材质分配；地刺改为「阶段切换时才刷色」并缓存渲染体数组。

## 6. 性能：每帧全场景查找（已修）

`ItemPedestal` / `Altar` / `GambleRoom` / `ItemPickup` 每个 `Update` 都 `FindGameObjectWithTag("Player")`；
`HUD.UpdateBossBar` 每帧 `FindObjectOfType<BossEnemy>()`。

**修法**：`GameUtils.Player` 缓存（对象销毁后自动失效重查）；HUD 缓存 Boss 引用并 0.5s 节流扫描。

## 7. 手感：冲刺没有无敌帧（已补）

`PlayerController` 的 Shift 冲刺纯位移，穿弹幕时照吃伤害，冲刺因此只剩「跑得快」。
**修法**：起步时 `GrantInvuln(DashDuration + 0.05)`。

## 8. 杂项（已修）

- 避障射线打的是 `Default` 层，把旁边敌人和玩家也当墙，敌人会绕着同伴打转。新增 `Wall` 层（第 8 层），
  墙体归入该层，`EnemyBase` 只用墙体层做触须探测（层缺失自动退回 Default）。
- 世界文字里有 3 处把换行写成字面量 `\\n`（祭坛标签 2 处、道具标签的「[ F ] 拾取」1 处），
  屏幕上会直接显示 `\n`。
- 暂停时按 Esc：设置面板和 `GameManager` 都响应，关设置会顺带把游戏恢复；准备界面按回车还能
  在设置/图鉴开着时直接开局。已加互斥。
- `actives` drill 在「死亡之后」运行时取不到玩家（Unity 的 `FindWithTag` 只找激活对象，死亡时玩家被
  `SetActive(false)`），drill 已改为先重开回准备界面。

---

# 第二轮（同日晚）：三条玩家反馈的定位与修复

反馈：①某些怪物会变成一个光球 ②偶发的卡顿 ③场景上的灯泡总是会卡住移动。

三条都能在代码里找到确定成因，不是玄学。修复后新增 `visuals` drill（13 条断言）把结论固化，
原有 5 个 drill 全部重跑通过。

| drill | 结果 |
| --- | --- |
| `full` | 35 / 35，RUNTIME_ERRORS=无 |
| `visuals`（新增） | 13 / 13 |
| `death` | 4 / 4 |
| `actives` | 26 / 26 |
| `codex` | 16 / 16 |
| `scaling` | 5 / 5 |

## 1. 「某些怪物会变成一个光球」（已修）

**现象**：部分杂兵整只被一个亮球罩住，看不出是什么怪。

**成因**：`EnemyBase.AddEliteAura()` 给精英怪挂了一个 **不透明的发光球**
（`VisualFactory.CreateGlow` 用的是 Standard 材质、alpha=1、开了自发光），
半径 0.9；而 `MarkElite()` 又把整只怪放大 1.3 倍，于是球体世界直径 1.17，
身体只有 0.86 × 1.35 —— 球比身体还宽，模型被完全吞掉。精英概率随层数到 22%，
所以是「某些」怪。

**修法**（三层）：
- 新增 `Assets/Resources/Shaders/AdditiveGlow.shader`（`Blend One One`、`ZWrite Off`、
  径向衰减贴图），所有「发光」统一走加色混合：只叠亮度，不会遮住背后的模型。
- `VisualFactory.CreateGlow` 改用该 shader + **共享材质**（原来每次调用都 `new Material`）。
- 精英标记改成「脚下金色光环 `CreateAura`（平铺方片，厚度 0）+ 体心一点小加色光斑」，
  点光强度 1.6 → 1.1。本体永远完整可见。

**验证**：`visuals` V3/V4/V5/V6 —— 有光环、厚度 0.000、身上无实心罩球、体宽 0.86 正常显示。
截图对比（精英 vs 普通怪同屏）：精英区域亮度过曝占比 2.2%、标准差 35.8，
普通怪 3.1% / 39.8 —— 精英不再是「一片亮」，细节保留。

## 2. 「偶发的卡顿」（已修）

**成因**：每次命中都在**新建对象**，不是池化：
- `ImpactFx.Emit`：命中/暴击/爆炸各 `new GameObject` + `AddComponent<ParticleSystem>()` + 20 行模块配置；
- `DamageNumber.Spawn`：每次伤害数字 `new GameObject` + `AddComponent<TextMesh>()`；
- `Bullet.SpawnHitFlash` / `EnemyProjectile.Spawn`：`CreateGlow` → `CreatePrimitive` → **每次 new 一个材质**，
  材质随对象销毁也不会回收（8 秒压测里材质数从 1334 一路涨到 2725）；
- `HUD.Update` 每帧 `Mathf.RoundToInt(x).ToString()` 和楼层/诅咒/挑战/冷却 4 处字符串插值；
- `Music` 首次切到某情绪时**在主线程现算**整首曲子（几十毫秒），第一次进 Boss 房正好卡在开战瞬间。

**修法**：
- 新增 `FxPool`（粒子迸溅 18 个 / 加色光团 24 个常驻复用）+ `FxTimer`（到点隐藏不销毁）；
  `ImpactFx` 全部改走池，`Hit` 顺带带一下闪白。
- 新增 `DamageNumber` 池（40 个）与 `EnemyProjectile` 池（96 个）。
- `Bullet.SpawnHitFlash` 改用 `ImpactFx.Flash`（池化的加色光团）。
- `HUD` 所有每帧文本加「值没变就不重绘」缓存；`TrialRoom` 的世界文字同理。
- `Music.Warm()` + `GameBootstrap` 在准备界面分两帧预合成探索曲/战斗曲。

**压测对比**（`PerfProbe`，编辑器内，同一台机，8 秒）：

| 场景 | 指标 | 修前 | 修后 |
| --- | --- | --- | --- |
| `hit`（持续命中特效） | p50 / p95 / max (ms) | 14.70 / 21.11 / 34.08 | **6.33 / 10.40 / 16.87** |
| | 材质净增 | 762 | **0** |
| | 材质总数 | 1343 | **573** |
| `fight`（弹幕 + 刷怪） | p50 / p95 / max (ms) | 18.49 / 29.95 / 40.76 | **2.25 / 8.10 / 41.93** |
| | 材质净增 | 1327 | **168** |
| | 材质总数 | 2725 | **741** |

复现命令：`PerfProbe.Run("hit", 8f)` / `Run("fight", 8f)`，结果写 `Assets/_PerfReport.txt`。

## 3. 「场景上的灯泡总是会卡住移动」（已修）

**现象**：贴着墙走，走到墙上的壁灯（火盆 + 火苗光球）附近会被顶住 / 卡一下。

**成因**：`RoomBuilder.BuildBraziers` 用 `VisualFactory.CreatePrimitive` 造火盆，
而 `CreatePrimitive` 自带 Collider —— 碎石、地砖、嵌条、柱顶都显式 `Destroy` 了碰撞体，
**唯独火盆漏了**。火盆是横置胶囊（半径 0.25），中心在 y=1.55、离墙内面只有 0.85 米：
玩家胶囊半径 0.40、高度 0..1.60，正好在胸口高度与它相交。于是玩家要么被顶停，
要么被挤到墙角卡住。整层 28 个壁灯 × 每间房两个，走墙边必踩。

**修法**：
- 火盆去掉碰撞体（墙面装饰，人从下面走过），柱顶也一并去掉（3.05 米高，本来就够不着）。
- 火苗换成加色光球并加 `BrazierGlow`：双层正弦抖动亮度/尺寸（像火），
  同时按玩家距离（> 24 米）关灯 —— 28 个点光源不再全部常亮。

**验证**：`visuals` V9（火盆/柱顶碰撞体数 = 0）。
物理实测：把玩家放在壁灯正前方朝墙推，最终停在距墙 `0.40`（= 胶囊半径，紧贴墙面），
即已经穿过壁灯所在位置；修复前会被壁灯挡在距墙 1.5 米处。

## 4. 顺手修掉的其它问题

- **Boss 有 5.3 米高，穿出 3 米墙顶**：`BossEnemy.Start()` 是「先按 2.8 米建模型 → 再整体 ×1.9」，
  碰撞体却只有 2.19 米，视觉与判定严重不符。改为先放大根节点再建外观，外观世界高度锁 2.8 米。
  验证 `visuals` V7/V8：高度 2.80，脚底 0.04。
- **两种 Boss 一直用占位方块**：`boss_arcanist` / `boss_summoner` 在 `Resources/Art/Enemies` 里没有对应预制体，
  `ArtLibrary.Spawn` 返回 null 直接掉到方块。补了这两个预制体（法师 / 机器人），
  并在 `BossEnemy` 里加了「缺专用模型就退回通用 boss」的兜底。
- **暴击子弹不变色**：`Bullet.SetCritical` 用的是 `SetColor`（只看自身渲染体），
  有正式子弹模型时渲染体在子级，上色无效。改用 `Tint`。
- 世界文字里残留的字面量 `\\n`（限时讨伐牌）一并修掉。

## 5. 新增的开发工具

- `Assets/Scripts/Debug/PerfProbe.cs` —— 帧时间 / GC / 材质数采样，写 `Assets/_PerfReport.txt`。
- `PlaytestDrill` 新增 `visuals` 模式 —— 上面所有表现层断言的自动化版本。

---

## 未处理 / 后续建议

1. ~~**命中特效未池化**~~：已改对象池。
2. **音频为运行时合成**（`Music` / `Sfx`），位置已集中，换正式音效只需改 `Sfx.Play` 与 `Music.Clip`。
   目前首次合成已挪到准备界面，若以后曲子更长，建议改成后台线程算 buffer、主线程只 `SetData`。
3. **美术为程序生成占位模型**，`Resources/Art/{分类}/{键}.prefab` 可整体替换，玩法代码不用动。
4. **无中途存档**：重开走重载场景；局外进度（魂晶/升级/解锁/角色）已持久化到 PlayerPrefs。
5. 仅键鼠操作，无手柄/按键重绑定。
6. 关卡装饰（碎石、壁灯、立柱）仍是逐房间生成的独立物体，房间多了顶点/批处理会上升；
   若要支持更大层数，建议把同材质装饰合并成静态网格。

## 变更文件

新增：`Assets/Scripts/UI/ItemCodex.cs`
修改：
`Scripts/Core/{VisualFactory,GameUtils,GameBootstrap,GameManager,MetaProgress}.cs`、
`Scripts/Enemy/{BossEnemy,EnemyBase}.cs`、
`Scripts/Dungeon/{DungeonRoom,TrapSpike,RoomBuilder,Altar,GambleRoom}.cs`、
`Scripts/Player/PlayerController.cs`、
`Scripts/Item/{ItemPedestal,ItemPickup}.cs`、
`Scripts/UI/{HUD,MetaMenu,ItemLabel}.cs`、
`Scripts/Debug/PlaytestDrill.cs`、
`ProjectSettings/TagManager.asset`（新增 Wall 层）。

---

# 第三轮（次日）：输入层、UI 打磨与检查点存档

前两轮把"坏的"修好了，这一轮补的是**缺的**：手柄与改键、界面反馈、局内断点续玩。
判定标准仍是"能自动化量"，所以新增了 `input` / `save` 两个 drill，共 48 项断言。

| drill | 结果 |
| --- | --- |
| `full` | 35 / 35，RUNTIME_ERRORS=无 |
| `death` | 4 / 4 |
| `actives` | 26 / 26 |
| `codex` | 16 / 16 |
| `scaling` | 5 / 5 |
| `visuals` | 13 / 13 |
| `input`（新增） | 24 / 24 |
| `save`（新增） | 24 / 24 |
| UI 几何审计 | issue = 0（含新增的按键面板与准星） |

## 1. 输入层：从"散落的 GetKeyDown"到可重绑 + 手柄

**原来的问题**：`Q/E/F/Shift` 分别硬写在 `PlayerInventory` / `ItemPedestal` / `Altar` /
`GambleRoom` / `PlayerController` 里，改不了；瞄准是 `ScreenPointToRay(Input.mousePosition)`，
**没有鼠标就完全不能玩**（手柄只能走左摇杆那条已配好的旧轴，视角还必须用鼠标准星）。

**做法**：新增 `Scripts/Core/GameInput.cs` + `GameInputDriver`（`RuntimeInitializeOnLoadMethod` 自建，
不占场景物件）：

- 10 个动作（射击/冲刺/交互/主动 1·2/暂停 + 四向移动）各有可重绑的 `KeyCode`，存 `PlayerPrefs`；
  目标键被占用时**两个动作互换**，不会出现一个键触发两个动作。
- 手柄固定映射：A 射击 · B 冲刺 · X 交互 · LB/RB 主动 · Start 暂停；右摇杆瞄准（相机相对向量），
  松开后保持朝向 0.7 秒，避免瞄一下立刻弹回鼠标。
- `InputManager` 里补了 4 个轴：`JoyMoveX/Y`（轴 0/1）、`JoyAimX/Y`（轴 4/5），死区 0.2。
  **注意**：这是 `ProjectSettings` 文件，编辑器启动时读一次，改完必须重启编辑器才生效
  —— 没重启时 `GetAxisRaw` 每帧抛 `ArgumentException`，`GameInput.AxesReady` 会先探一次并降级。
- 调试/验收用的确定性注入：`GameInput.SetOverride(move, aim)`，无手柄的机器上也能量到双摇杆那半边逻辑。

调用点全部改为走这一层：`PlayerController`（移动/冲刺/朝向）、`PlayerCombat`（开火）、
`PlayerInventory`（Q/E）、`Altar` / `GambleRoom` / `ItemPedestal`（F）、`GameManager`（暂停）。

## 2. UI：准星、音效、焦点、动效、设置扩展

- **准星**（`ReticleUI`）：四角括号 + 中心点，跟鼠标；右摇杆接手时收成屏幕中心的圆环
  —— 手柄没有光标，留着鼠标准星会骗人。可在设置里关。
  *坑*：第一版把全屏容器写成拉伸矩形又给它 `anchoredPosition`，等于把整块全屏矩形搬走，
  UI 审计立刻报 68 条出屏。改成"容器不动、搬内部枢轴节点"，并用
  `RectTransformUtility.ScreenPointToLocalPointInRectangle` 换算 + 16px 夹取。
- **UI 音效**（`UISfx`）：悬停/点击/选中各自一声，悬停带 45ms 节流（快速扫过一列按钮不会爆音），
  `UIFactory.CreateButton` 统一挂上，另有 1.035× 悬停缩放。
- **焦点导航**（`UIFocus`）：`EventSystem` 不会自己找初始选中项，不设就永远只有鼠标能用。
  现在准备界面默认选中"开始一局"，暂停/死亡/通关/设置/按键面板都设默认焦点，
  键盘方向键与手柄左摇杆都能导航。
- **入场动效**（`UIFadeIn`）：面板淡入 + 从下方 18px 上浮，0.16s。
- **帧率读数**（`PerfOverlay`）：右下角，`FPS · 峰值 ms`，默认关。
- **设置面板扩到 8 行**：音乐/音效/屏幕震动/伤害飘字/准星/帧率/全屏/手柄状态，
  另有「按键设置」子面板（10 行，点「改」进入捕获态，Esc 取消）。
  卡片加 `FitToScreen`，窄屏/超宽整体等比缩小。
- **震动倍率**接进 `CameraFollower.Shake`：设 0 时直接返回，眩晕症友好。
- **伤害飘字**受 `GameSettings.DamageNumbers` 控制。
- **HUD 键位提示跟着绑定表走**：改键后左下角"SHIFT 冲刺"与 Q/E 槽位立刻刷新（`GameInput.Revision`）。

## 3. 检查点存档（`RunSave`）

每层落地 + 每次暂停写 `persistentDataPath/run_save.json`；准备界面出现「继续上局（第 N 层）」。

载荷：seed / 层 / 角色 / 统计 / 属性快照 / 背包（存**名字**，`ItemData` 是运行时
`ScriptableObject`，引用不能跨进程）/ 已清理与已到访房间坐标 / 当前房间 / 诅咒 / 世界坐标。

恢复顺序（踩过的坑都在里面）：

1. `Stats.Reset()` → `ApplyCharacter` → `MetaProgress.ApplyTo` → 按名字重建背包 →
   **最后**用快照整体覆盖属性。快照存的是最终值，重放修饰链会因 `ApplyCharacter` 的绝对赋值
   与 `luckFlat` 覆盖而漂移。
2. 诅咒直接写字段，不走 `Apply` —— 走 `Apply` 会把虚弱再乘一次 0.7。
3. 房间只回填 `IsCleared`/`WasVisited`，**不调 `MarkCleared`**（会重复发金币、重复消耗诅咒、
   Boss 房还会重复触发通关判定）。
4. 死亡 / 通关 / 重开 / 返回主菜单作废存档。

**两个真实缺陷，是被 drill 逼出来的**：

- **续玩时没有恢复种子**：第一版在同一个场景里就地重建，`dungeon.Build` 用的是新的随机种子，
  于是"已清理房间"落在另一张图上，`save` drill 的 S21 直接失败。
  修法：恢复时 `seed = data.seed` 并 `dungeon.Initialize(..., data.seed)` 换回根种子
  （`DungeonManager` 每层用 `nextSeed + floor * 7919` 派生子种子）。
- **重载场景后 `GameManager.Bootstrap` 悬空**：`GameManager` 是 `DontDestroyOnLoad`，
  新场景里 `GameBootstrap.Awake` 新建的 `GameManager` 会因为单例检查自杀，而
  `gm.Bootstrap = this` 设在了那个自杀的实例上。修法：`Awake` 里**优先复用已有实例**并重新绑定。

## 4. 顺手修掉的

- `EventManager.ClearAll()` 漏了 `OnRunStarted`（声明了但没清）：多次 `Awake` 会让
  `OnRunStarted` 监听器线性增长。已补。
- 暂停面板新增「道具图鉴」入口后，图鉴里按 Esc 会同时关图鉴**和**取消暂停
  （`GameManager` 只挡了 `SettingsPanel`）。现在两个面板都挡。
- 准备界面有了默认焦点后，回车会同时触发 `Submit`（点按钮）与 `MetaMenu.Update` 里的
  `BeginRun`。改成"有焦点时交给 `EventSystem`，无焦点才走快捷键"。
- `A2 GameManager 已建立` 偶发误报：菜单项可能在 `Bootstrap.Awake` 之前被执行，
  drill 已改为等 60 帧再判，不再把竞态记成缺陷。

## 5. 性能

`PerfProbe` fight 8s（编辑器内）：

| 指标 | 第二轮后 | 本轮 |
| --- | --- | --- |
| p50 / p95 / max (ms) | 3.70 / 6.32 / 9.87 | 0.93 / 1.49 / 11.00 |
| 材质净增 | 1 | 1 |
| GC 次数 / 分配 | 0 / 4183 KB | 3 / 913 KB |

新增的每帧 UI 开销被"值没变就不重绘"挡住了：准星只在位移超过 0.01 时才写入坐标，
键位提示只在 `GameInput.Revision` 变化时重算，帧率读数 0.35s 才取一次样。

## 6. 仍未处理

1. **手柄只在"轴已登记"这个层面上验过**：本机没有手柄，`input` drill 用注入量的是
   摇杆解算与朝向/位移链路，`AxesReady` 验的是 `InputManager` 登记情况；真实手感需要接一只验证。
2. 存档是**层粒度**，层内只记房间与属性，不记敌人与摆设（重建后敌人会按新的随机分布刷新）。
3. 世界坐标存了但恢复时用房间中心（坐标可能落在重建后已变化的摆设上）。
4. 音效仍是运行时合成；美术仍是程序生成占位。

## 变更文件

新增：
`Scripts/Core/{GameInput,GameSettings,RunSave}.cs`、
`Scripts/UI/{ReticleUI,UISfx,PerfOverlay,KeyBindingPanel}.cs`

修改：
`Scripts/Core/{GameBootstrap,GameManager,GameEvent,CurseSystem,RunStats,CameraFollower,Sfx}.cs`、
`Scripts/Player/{PlayerController,PlayerCombat,PlayerInventory,PlayerStats}.cs`、
`Scripts/Dungeon/{Altar,GambleRoom,DungeonRoom}.cs`、
`Scripts/Item/ItemPedestal.cs`、
`Scripts/UI/{HUD,MetaMenu,SettingsPanel,UIFactory,DamageNumber}.cs`、
`Scripts/Debug/{PlaytestDrill,UiAudit}.cs`、
`Editor/DrillMenu.cs`、
`ProjectSettings/InputManager.asset`（新增 JoyMoveX/Y、JoyAimX/Y 四轴）
