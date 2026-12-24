# Project_Overview — 项目结构与脚本职责总览

> **已封印（2026-12-23）**：本文为当日现状快照，内容不再修改。

> 分析基准：当前工作区 `AnUnfinishedScene` 的实际代码与场景/预制体序列化数据（2026-12-23）。
> 本文仅做现状记录，不提出改动方案；评估与建议见 `Design_Review.md`、`Refactoring_Plan.md`。
> 所有结论以 `.cs` 源码行号及 `.unity` / `.prefab` / `.asset` 中的实际引用为依据。

---

## 1. 项目规模与定位

| 项 | 实测值 |
| --- | --- |
| C# 脚本总数 | **24 个**（手写 23 个 + Input System 自动生成 1 个 `Assets/Scripts/Generated/InputSys.cs`） |
| 程序集定义（asmdef） | **6 个**（5 个运行时 + 1 个 Editor-only） |
| 场景 | `Level_1.unity`、`Level_2.unity`、`Level_3.unity`（均在 Build Settings 中），另有 `SampleScene.unity` 不在 Build Settings |
| 调参 / 数据资产 | `Assets/Resources/Data/` 下 9 个 SO：`CastSpawn_SO_L1~L3`、`Dialogue_SO_1~3`、`MaterialSprite_SO_L1~L3` |
| 预制体 | 31 个（其中 29 个 `paper/*.prefab` 挂 `Movable`，`CastIcon.prefab` 挂 `CastIconButton`，`rooster.prefab` 挂 `playerMove`） |
| 游戏形态 | 皮影戏主题的 2D/3D 混合场景：幕后 3D 纸片摆放与灯光投影 → 幕前 2D 影子平台跳跃 → 碰门换关；开场对话 + 生成菜单 + Tab 相机切换 |

### 1.1 目录与程序集分布

```
Assets/Scripts/
├── Foundation/   Unfinished.Foundation    (references: 无)                    1 个 .cs
├── Data/         Unfinished.Data          (references: 无)                    3 个 .cs
├── Logic/        Unfinished.Logic         (references: Foundation, Data)      3 个 .cs
├── Generated/    Unfinished.Generated     (references: Unity.InputSystem)     1 个 .cs  [自动生成，禁改]
├── Presentation/ Unfinished.Presentation  (references: 上述 4 个 + InputSystem) 15 个 .cs
└── Editor/       Unfinished.Editor        (includePlatforms: Editor, references: Unfinished.Data) 1 个 .cs
```

分层方向为 `Presentation → Logic → Data / Foundation`；`Generated` 为叶子层，`Editor` 只依赖 `Data`。当前 6 个 asmdef 的 `references` 均未出现反向越层引用（`compile-gate.ps1` 的守卫会检查这一点）。

### 1.2 功能模块划分

按代码实际职责（而非仅按目录）可划分为 7 个功能模块：

| 模块 | 脚本 | 说明 |
| --- | --- | --- |
| M1 启动与驱动骨架 | `Singleton.cs`、`GameRoot.cs`、`ISceneRoot.cs`、`SceneTransition.cs`、`TransitionMask.cs` | 唯一常驻单例、唯一 `Update`/`FixedUpdate` 驱动点、场景根注册表、跨关转场与黑幕 |
| M2 输入与场景契约 | `InputSnapshot.cs`、`InputProvider.cs`、`InputSys.cs`（未使用） | 输入快照值类型、运行时键盘/鼠标采样；生成输入类双轨并存 |
| M3 全局事件与命名 | `EventCenter.cs`、`SceneName.cs` | 6 个静态事件、关卡场景名约定 |
| M4 数据配置 | `MatSprite_SO.cs`、`CastSpawn_SO.cs`、`Dialogue_SO.cs` | 影子映射表、可放置皮影表、开场对话文本表 |
| M5 幕后摆放与相机 | `CameraController.cs`、`MoveController.cs`、`Movable.cs` | Tab 相机飞行切换、3D 拾取/平移/推拉/旋转、移动边界与高亮 |
| M6 影子与玩家 | `CreatShadow.cs`、`playerMove.cs` | 灯光投影生成 2D 影子与公鸡实例、影子平台上的跳跃与出屏重置 |
| M7 UI 与编辑器工具 | `CastIconButton.cs`、`CastIconList.cs`、`CastSpawner.cs`、`DialogueUI.cs`、`SpawnMenuControl.cs`、`TagSelectorDrawer.cs` | 生成菜单图标、按索引生成皮影、逐字对话、菜单显隐、Tag 下拉绘制 |

---

## 2. 核心入口与主要运行流程

### 2.1 入口

`GameRoot` 是全工程唯一真单例（`Singleton<GameRoot>`，`DontDestroyOnLoad`），挂载于运行时按需创建的对象（源码中无场景实例，由 `Singleton<T>.Instance` 首次访问时创建，见 `Singleton.cs:17-23`）。`GameRoot.Awake()`（`GameRoot.cs:20-34`）按序完成：

1. `base.Awake()` → 设置 `_instance` 并 `DontDestroyOnLoad(gameObject)`；
2. 重复实例则 `enabled = false` 并立即返回；
3. `new InputProvider()` + `Init()`（订阅 `EventCenter.InputEnabledChanged`）；
4. `SceneTransition.CreatePersistent()` → 创建常驻 `SceneTransition` 与常驻 `TransitionMask`（Overlay Canvas，sortingOrder=32760）。

### 2.2 驱动帧序（`GameRoot.cs:66-100`）

| 帧 | 顺序 |
| --- | --- |
| `Update()` | `AttachPending()` → `_inputProvider.Tick()` → 取 `RenderSnapshot` → 以 `Time.unscaledDeltaTime` 遍历 `_sceneRoots` 调用 `IRenderTicked.RenderTick(dt, in input)` |
| `FixedUpdate()` | `AttachPending()` → `InputProvider.BeginStep()` → 取 `Snapshot` → 以 `Time.fixedDeltaTime` 遍历 `_sceneRoots` 调用 `IPhysicsTicked.FixedTick(dt, in input)` → `InputProvider.EndStep()` |

`ISceneRoot.Order` 升序装配/分发：`SceneOrder.Entry = int.MinValue`（`DialogueUI`）、`Player = -100`（`playerMove`）、`World = 0`（`MoveController`）、`Camera = 100`（`CameraController`）。注册（`OnEnable`） deferred 到下一驱动帧 `Attach()`，通过稳定插入排序保证同序按注册先后（`GameRoot.cs:102-133`）。

### 2.3 主玩法链路（按实际场景序列化数据）

```
启动 GameRoot
  ├─ DialogueUI.Attach() [Entry] → 禁用输入 → 逐字显示 Dialogue_SO_1 → 点击/空格推进 → 结束恢复输入 + 发 DialogueFinished
  ├─ SpawnMenuControl 收到 DialogueFinished → 显示生成菜单
  ├─ 点击图标 (CastIconButton.OnClicked) → EventCenter.CallSpawnCastByIndex(i)
  │     └─ CastSpawner.OnSpawnRequested(i) → 从 CastSpawn_SO 取 prefab → Instantiate → 配置 Movable 边界/InitPos
  ├─ 幕后摆放：MoveController.RenderTick → 点击拾取 Movable + 高亮 → WASD/QE/RT 移动旋转
  ├─ Tab 键 → CameraController.RenderTick → FlyIntoScreen 协程 → 切到 screenCam → EventCenter.CallChangeCamera(true)
  │     ├─ CreatShadow.OnChangeCamera(true) → Generate() 投影生成 2D 影子 + SpawnPlayer() 生成公鸡（挂 playerMove）
  │     └─ SpawnMenuControl.OnChangeCamera(true) → 隐藏生成菜单
  ├─ 幕前玩法：playerMove.FixedTick → 地面射线 → 输入 → 翻转/速度/跳跃 → 出屏回初始点
  └─ 碰 "Door" 标签 → playerMove.TryEnterDoor() → GameRoot.RequestNextLevel()
        └─ SceneTransition.CoTransition → TransitionMask 淡入 → LoadScene(Level_n+1) → 淡出
```

**关键事实**：幕前玩法主角（公鸡 `rooster.prefab`）不是场景常驻物体，而是切到幕前视角时由 `CreatShadow.SpawnPlayer()` 运行时生成；切回幕后时由 `ClearPlayer()` 销毁。

---

## 3. 逐脚本职责清单（全部 24 个）

> 字段/方法行号均指对应文件；「生命周期」列只列真实出现的方法；「依赖」分「本脚本用到」与「被谁调用/引用」。

### M1 启动与驱动骨架

#### 1. `Assets/Scripts/Foundation/Singleton.cs`
- **模块 / 类型**：M1，`Unfinished.Foundation.Singleton<T> : MonoBehaviour`（泛型基类）
- **核心职责**：常驻单例基类；首次访问 `Instance` 时查找或创建 GameObject 并挂 `DontDestroyOnLoad`。
- **重要成员**：`static T Instance`（11-27，`FindFirstObjectByType<T>()` + `new GameObject` 兜底）、`protected virtual void Awake()`（29-39，重复实例 `Destroy(gameObject)`）。
- **Unity 生命周期**：`Awake`。
- **依赖 / 被依赖**：仅 UnityEngine；`GameRoot : Singleton<GameRoot>`（`GameRoot.cs:12`），`GameRoot.Awake()` 调 `base.Awake()`（22）。
- **输入 / 输出**：输入 = 场景中已有 `T` 组件或类型名；输出 = 全局静态实例 `T`。传递方式：静态属性。
- **名实一致**：一致。注释（6 行）明确提示派生类重复实例时序坑，与 `GameRoot.cs:24-29` 处理相呼应。

#### 2. `Assets/Scripts/Presentation/Root/GameRoot.cs`
- **模块 / 类型**：M1，`sealed class GameRoot : Singleton<GameRoot>`
- **核心职责**：全场唯一常驻组合根；持有 `InputProvider` 与 `SceneTransition`；维护按 `Order` 排序的场景根列表与待装配队列；唯一 `Update`/`FixedUpdate` 分发点。
- **重要成员**：`_sceneRoots`、`_pendingAttach`（14-15），`_sceneTransition`、`_inputProvider`（17-18），`Awake()`（20-34），`RequestNextLevel()`（36-39），`OnDisable()`（41-47），`RegisterSceneRoot`/`UnregisterSceneRoot`（50-64），`Update()`（66-80），`FixedUpdate()`（82-100），`AttachPending()`（102-124），`InsertByOrder()`（127-133）。
- **Unity 生命周期**：`Awake`、`OnDisable`、`Update`、`FixedUpdate`（全工程唯一允许处）。
- **依赖 / 被依赖**：`Singleton<GameRoot>`、`InputProvider`、`SceneTransition`、`ISceneRoot`/`IRenderTicked`/`IPhysicsTicked`、`InputSnapshot`、`EventCenter`（间接）；被 4 个 `ISceneRoot` 实现者（`CameraController:13-14`、`MoveController:14-15`、`playerMove:11-12`、`DialogueUI:13-14`）及 `playerMove.TryEnterDoor()`（50）调用。
- **输入 / 输出**：输入 = 各组件注册、Unity 帧时钟、InputProvider 快照；输出 = `RenderTick`/`FixedTick` 分发与输入快照 `in InputSnapshot`。传递方式：接口调用 + `readonly struct` 按 `in` 传参。
- **名实一致**：一致，且与 `AGENTS.md` §5 的"唯一驱动入口"定位相符（但 §5 文本称 `FixedUpdate` 已删除，与代码不符，见 `Design_Review.md` 文档漂移条目）。

#### 3. `Assets/Scripts/Presentation/ISceneRoot.cs`
- **模块 / 类型**：M1，`Unfinished.Presentation` 下的静态类 `SceneOrder` + 3 个接口
- **核心职责**：定义场景根契约与装配顺序常量，解耦 `GameRoot` 与具体业务组件。
- **重要成员**：`SceneOrder.Entry/Player/World/Camera`（6-18），`ISceneRoot.Order`/`Attach()`（21-28），`IRenderTicked.RenderTick(float, in InputSnapshot)`（31-34），`IPhysicsTicked.FixedTick(float, in InputSnapshot)`（36-39）。
- **Unity 生命周期**：无（纯契约）。
- **依赖 / 被依赖**：`using Unfinished.Logic`（InputSnapshot）；被 `GameRoot` 及 4 个实现者使用。
- **输入 / 输出**：契约定义，无运行时数据。
- **名实一致**：一致；接口隔离做得较干净（渲染帧与物理帧分开）。

#### 4. `Assets/Scripts/Presentation/Root/SceneTransition.cs`
- **模块 / 类型**：M1，`sealed class SceneTransition : MonoBehaviour`
- **核心职责**：跨关换场流程控制（黑幕淡入 → 加载下一关 → 淡出），由 `GameRoot` 常驻持有。
- **重要成员**：`CreatePersistent()`（16-24，自建 DontDestroyOnLoad GameObject + `TransitionMask`），`RequestNextLevel()`（27-40，按 `SceneName.TryGetLevelId` 推导下一关），`LoadLevel(int)`（43-63，校验 id 与 `Application.CanStreamedLevelBeLoaded`），`CoTransition(string)`（65-96）。
- **Unity 生命周期**：协程（`StartCoroutine`）、`SceneManager.LoadScene`；无 `Update`/`Awake`。
- **依赖 / 被依赖**：`SceneName`、`TransitionMask`、`UnityEngine.SceneManagement`；被 `GameRoot.Awake()`（33）与 `GameRoot.RequestNextLevel()`（38）调用。
- **输入 / 输出**：输入 = 当前场景名 / 目标 levelId；输出 = 场景切换副作用与 `bool` 返回值。
- **名实一致**：一致。

#### 5. `Assets/Scripts/Presentation/UI/TransitionMask.cs`
- **模块 / 类型**：M1 / M7 交界，`sealed class TransitionMask : MonoBehaviour`
- **核心职责**：全屏黑色遮罩，运行时自建 Overlay Canvas 与 Image，提供淡入/淡出协程并按透明度控制 `raycastTarget`。
- **重要成员**：`SortingOrder = 32760`（11）、`fadeDuration = 0.25f`（14）、`FadeDuration`/`IsCovered`（18/20，未被调用）、`CreatePersistent()`（22-42）、`CoFadeIn()`/`CoFadeOut()`/`CoFade()`（50-78，用 `Time.unscaledDeltaTime`）、`SetAlpha()`（80-88）。
- **Unity 生命周期**：协程；无 `Update`。
- **依赖 / 被依赖**：`UnityEngine.UI`；仅被 `SceneTransition` 使用（16-24、67、85、93）。
- **输入 / 输出**：输入 = 起止 alpha；输出 = Image.color.alpha 与 raycastTarget。
- **名实一致**：一致；不依赖场景对象，符合常驻层设计。

### M2 输入与场景契约

#### 6. `Assets/Scripts/Logic/Input/InputSnapshot.cs`
- **模块 / 类型**：M2，`readonly struct InputSnapshot`
- **核心职责**：纯数据输入快照，供渲染帧与物理帧消费。
- **重要成员**：10 个只读字段 `Move`、`JumpPressed`、`TabPressed`、`PointerPressed`、`PointerPosition`、`ForwardHeld`、`BackHeld`、`RotateLeftHeld`、`RotateRightHeld`、`SubmitPressed`（7-16）及 10 参构造函数（18-40）。
- **Unity 生命周期**：无。
- **依赖 / 被依赖**：仅 `UnityEngine.Vector2`；由 `InputProvider` 构造（48、75、80、86、92-93），被 `ISceneRoot.cs`、`GameRoot.cs`、`CameraController.cs`、`MoveController.cs`、`playerMove.cs`、`DialogueUI.cs` 消费。
- **输入 / 输出**：输入 = 采样布尔与向量；输出 = 不可变快照值。
- **名实一致**：一致；是分层中"Logic 不碰场景"的正面样例。

#### 7. `Assets/Scripts/Presentation/Input/InputProvider.cs`
- **模块 / 类型**：M2，`sealed class InputProvider`（纯 C# 类，位于 Presentation 层）
- **核心职责**：直接读 `Keyboard.current` / `Mouse.current` 采样输入，维护 `RenderSnapshot` 与 `Snapshot`（物理步）两份快照，并响应输入启用开关。
- **重要成员**：`_enabled`（9）、`_render`/`_step`（10-11）、`_jump`（12）、`RenderSnapshot`/`Snapshot`（14-15）、`Init()`/`Dispose()`（17-26，订阅/退订 `EventCenter.InputEnabledChanged`）、`OnInputEnabledChanged`（28-33）、`Tick()`（35-76）、`BeginStep()`（78-82）、`EndStep()`（84-87）、`Clear()`（89-94）。
- **Unity 生命周期**：无（由 `GameRoot.Update`/`FixedUpdate` 显式调用）。
- **依赖 / 被依赖**：`UnityEngine.InputSystem`（`Keyboard`/`Mouse`）、`InputSnapshot`、`EventCenter`；由 `GameRoot` 持有（18、31-32、45-46、71-72、89-99）。
- **输入 / 输出**：输入 = 硬件键盘/鼠标状态 + `InputEnabledChanged` 事件；输出 = 两个 `InputSnapshot`。传递方式：属性拉取。
- **名实一致**：一致；注意它并**未**使用 `Generated/InputSys.cs` 定义的操作资产。

#### 8. `Assets/Scripts/Generated/InputSys.cs`
- **模块 / 类型**：M2，`partial class @InputSys : IInputActionCollection2, IDisposable`（自动生成，1860 行）
- **核心职责**：由 `Assets/Scripts/Presentation/Input/InputSys.inputactions` 通过 InputActionCodeGenerator 1.20.0 生成的强类型输入映射（Player 9 个 action、UI 10 个 action、5 套 ControlScheme）。
- **重要成员**：`asset`（JSON 内联 InputActionAsset，82-1165）、`Player`/`UI` 嵌套结构与 `IPlayerActions`/`IUIActions` 回调接口（1282-1858）、`Enable`/`Disable`/`Dispose`。
- **Unity 生命周期**：无（普通 C# 类）。
- **依赖 / 被依赖**：`Unity.InputSystem`；**全工程手写代码零引用**（`grep` 确认仅 `InputProvider.cs:2` 有 `using UnityEngine.InputSystem`）。`InputSys.inputactions` 则登记在 `ProjectSettings/EditorBuildSettings.asset` 的 `m_configObjects` 中。
- **输入 / 输出**：输入 = InputActionAsset JSON；输出 = 强类型 action 访问器。
- **名实一致**：文件名与生成物一致；属于"存在但未被使用的双轨输入资产"。

### M3 全局事件与命名

#### 9. `Assets/Scripts/Logic/EventCenter.cs`
- **模块 / 类型**：M3，`static class EventCenter`
- **核心职责**：全局静态事件总线，以 `event` + `CallXxx` 发布方法成对组织。
- **重要成员**（6 组事件）：
  - `ChangeCamera(bool)` / `CallChangeCamera`（7-12）：发布 `CameraController.cs:87,122`；订阅 `CreatShadow.cs:46`、`SpawnMenuControl.cs:21`
  - `GetKey(string)` / `CallGetKey`（14-19）：**无发布、无订阅**
  - `TouchDoor()` / `CallTouchDoor`（21-26）：**无发布、无订阅**
  - `SpawnCastByIndex(int)` / `CallSpawnCastByIndex`（28-33）：发布 `CastIconButton.cs:31`；订阅 `CastIconList.cs:79`（空实现）、`CastSpawner.cs:21`
  - `InputEnabledChanged(bool)` / `CallInputEnabledChanged`（35-40）：发布 `playerMove.cs:52`、`DialogueUI.cs:57,130`；订阅 `InputProvider.cs:19`
  - `DialogueFinished()` / `CallDialogueFinished`（42-47）：发布 `DialogueUI.cs:131`；订阅 `SpawnMenuControl.cs:22`
- **Unity 生命周期**：无（静态类，不随场景卸载清空订阅）。
- **依赖 / 被依赖**：仅 `System`；被 M1/M2/M5/M6/M7 共 9 个脚本使用。
- **输入 / 输出**：输入 = 发布方参数；输出 = 同步调用所有订阅者。传递方式：静态 `event Action<...>`。
- **名实一致**：命名与实现一致，但两个事件完全死代码，且 `ChangeCamera` 同时承担"相机切换完成的事实"和"生成影子/公鸡/隐藏菜单的命令trigger"两种语义。

#### 10. `Assets/Scripts/Logic/SceneName.cs`
- **模块 / 类型**：M3，`static class SceneName`
- **核心职责**：关卡场景名 `Level_正整数` 的生成、校验与 id 解析。
- **重要成员**：`LevelPrefix = "Level_"`（8）、`GetLevelName(int)`（10-13）、`CheckLevelName(string)`（16-19，未被调用）、`TryGetLevelId(string, out int)`（22-39，逐字符校验 ASCII 数字防 `int.TryParse` 放过 `+1`/全角数字）。
- **Unity 生命周期**：无。
- **依赖 / 被依赖**：仅 `System`；被 `SceneTransition.cs:33,35,53` 调用。
- **输入 / 输出**：输入 = 关卡 id 或场景名；输出 = 场景名或解析结果 `bool`。
- **名实一致**：一致，边界处理严谨。

### M4 数据配置

#### 11. `Assets/Scripts/Data/MatSprite_SO.cs`
- **模块 / 类型**：M4，`MatSprite_SO : ScriptableObject` + `MaterialSpritePair` + `TagSelectorAttribute`
- **核心职责**：影子贴图映射表（按名称子串匹配 3D 物体 → 2D 影子 Sprite 与碰撞/Tag/排序参数），并定义编辑器 Tag 选择特性。
- **重要成员**：`pairs`（12）、`MaterialSpritePair{name, sprite, isTrigger, tag, orderInLayer}`（16-27）、`TagSelectorAttribute : PropertyAttribute`（29-31）。
- **Unity 生命周期**：`CreateAssetMenu("Material Sprite SO/new")`；无运行时生命周期。
- **依赖 / 被依赖**：`UnityEngine`；`CreatShadow.database`（10）及 `CreatShadow.cs:104,127-130,135-148`；`TagSelectorAttribute` 被 `MatSprite_SO.cs:23` 与 `TagSelectorDrawer.cs:9` 使用。
- **输入 / 输出**：编辑器填写的静态配置；输出供 `CreatShadow` 读取。
- **名实一致**：一致；`PropertyAttribute` 放运行时 Data 程序集、Drawer 放 Editor 程序集，依赖方向正确。

#### 12. `Assets/Scripts/Data/CastSpawn_SO.cs`
- **模块 / 类型**：M4，`CastSpawn_SO : ScriptableObject` + `CastSpawnPair`
- **核心职责**：可放置皮影条目表；每项含 prefab、图标、可移动性、Tag、缩放、初始位置、移动边界。
- **重要成员**：`casts`（12）、`CastSpawnPair{castName, prefab, icon, isMovable, tag, scaleXYZ, initPosition, BorderXY, BorderZ}`（19-47，中文 Tooltip 说明字段语义与 GGJ 来源）。
- **Unity 生命周期**：`CreateAssetMenu("Material Sprite SO/Cast Spawn SO")`；无运行时生命周期。
- **依赖 / 被依赖**：`UnityEngine`；被 `CastIconList.config`（16）、`CastSpawner.config`（14）读取。
- **输入 / 输出**：编辑器配置 → UI 图标与实例生成参数。
- **名实一致**：一致。注意 `BorderXY`/`BorderZ` 命名保留 GGJ 旧字段，实际由 `CastSpawner.cs:60-65` 映射到 `Movable` 的 6 个边界字段。

#### 13. `Assets/Scripts/Data/Dialogue_SO.cs`
- **模块 / 类型**：M4，`Dialogue_SO : ScriptableObject`
- **核心职责**：开场对话逐句文本列表。
- **重要成员**：`sentences`（13）。
- **Unity 生命周期**：`CreateAssetMenu("Material Sprite SO/Dialogue SO")`；无运行时生命周期。
- **依赖 / 被依赖**：`UnityEngine`；被 `DialogueUI.dialogue`（17）读取。
- **输入 / 输出**：编辑器文本 → `DialogueUI` 逐字播放。
- **名实一致**：一致。

### M5 幕后摆放与相机

#### 14. `Assets/Scripts/Presentation/CameraController.cs`
- **模块 / 类型**：M5，`CameraController : MonoBehaviour, ISceneRoot, IRenderTicked`
- **核心职责**：Tab 键触发主相机飞向 `screenViewPoint` 并切换到 `screenCam`（幕前视角），反向飞回；飞行结束发布 `ChangeCamera`。
- **重要成员**：`Order => SceneOrder.Camera`（11）、`OnEnable/OnDisable` 注册/注销（13-14）、`Attach()` 空实现（16）、`mainCam`/`screenCam`/`screenRT`/`screenViewPoint`/`flyTime`/`flyCurve`（18-26）、`inScreenView`/`isSwitching`/`mainStartPos`/`mainStartRot`（28-32）、`Start()`（34-39，默认启用 mainCam）、`RenderTick()`（41-50）、`FlyIntoScreen()`（52-88）、`FlyBack()`（90-123）。
- **Unity 生命周期**：`OnEnable`、`OnDisable`、`Start`、协程（`Time.deltaTime`，64/106）。
- **依赖 / 被依赖**：`GameRoot`、`ISceneRoot`/`IRenderTicked`、`InputSnapshot`、`EventCenter`；`ChangeCamera(true)` → `CreatShadow`、`SpawnMenuControl`。
- **输入 / 输出**：输入 = `InputSnapshot.TabPressed`；输出 = 相机 enabled/transform 切换 + `EventCenter.CallChangeCamera(bool)`。
- **名实一致**：基本一致，但实际是"相机控制器 + 视角切换流程编排"，并间接驱动影子/公鸡生成。

#### 15. `Assets/Scripts/Presentation/MoveController.cs`
- **模块 / 类型**：M5，`MoveController : MonoBehaviour, ISceneRoot, IRenderTicked`
- **核心职责**：幕后皮影拾取与变换：点击选中并高亮，WASD 平移、Q/E 推拉、R/T 旋转，受 `Movable` 边界限制。
- **重要成员**：`Order => SceneOrder.World`（12）、`OnEnable/OnDisable`（14-15）、`Attach()` 空（17）、`mainCam`/`speed=3`/`rotateSpeed=60`（20-24）、`selected`/`movable`（26-27）、`RenderTick()`（29-40，检查 `mainCam.enabled`）、`HandlePick()`（42-60，`ScreenPointToRay` + `Physics.Raycast` + `GetComponentInParent<Movable>`）、`HandleMove()`（62-77）、`HandleRotate()`（79-87）。
- **Unity 生命周期**：`OnEnable`、`OnDisable`；无 `Start`/`Update`（`mainCam` 在 `RenderTick:31` 懒回退 `Camera.main`）。
- **依赖 / 被依赖**：`GameRoot`、`ISceneRoot`/`IRenderTicked`、`InputSnapshot`、`Movable`；被 `GameRoot` 驱动。
- **输入 / 输出**：输入 = `InputSnapshot`（Pointer/Move/ForwardHeld/BackHeld/Rotate*）+ 3D 射线命中；输出 = 直接改写 `selected.position`/`rotation` 与 `Movable.Highlight/ClearHighlight`。
- **名实一致**：一致；与 `playerMove`（2D 玩家）职责区分清楚。

#### 16. `Assets/Scripts/Presentation/Movable.cs`
- **模块 / 类型**：M5，`Movable : MonoBehaviour`
- **核心职责**：为 3D 纸片提供 6 向移动边界数据、初始位置记录与材质高亮/还原（通过 `MaterialPropertyBlock` 避免修改共享材质）。
- **重要成员**：`initPos`（9）、`maxUp/maxDown/maxLeft/maxRight/maxForward/maxBackward`（10-15）、`highlightColor`（18）、`MOVABLE`（20）、`rend`/`childRenderers`/`colorPropIds`/`originalColors`（21-24）、`InitPos` 属性（26）、`Awake()`（28-33）、`Highlight()`/`ClearHighlight()`（35-48）、`updateColors()`（49-56）、`GetAllRenderer()`（57-72）、`AddRenderer()`（74-88，探测 `_BaseColor`/`_baseColor`）。
- **Unity 生命周期**：`Awake`（缓存 `Renderer` 与 `initPos`）。
- **依赖 / 被依赖**：仅 UnityEngine；被 `MoveController`（26-27、46-59、64-73）与 `CastSpawner.cs:57-69` 直接读写；挂于 29 个 `paper/*.prefab`。
- **输入 / 输出**：输入 = 外部写入边界/开关/InitPos；输出 = 高亮颜色与边界属性供 `MoveController` 读取。
- **名实一致**：**部分不一致**——类名 `Movable` 暗示自身负责移动，实际移动逻辑全在 `MoveController`，本类只持有边界数据、位置锚点与高亮表现（数据 + 表现辅助）。

### M6 影子与玩家

#### 17. `Assets/Scripts/Presentation/CreatShadow.cs`
- **模块 / 类型**：M6，`CreatShadow : MonoBehaviour`（411 行，全工程最大脚本）
- **核心职责**：幕前视角开启时，按 `MatSprite_SO` 名称匹配场景中 3D `Renderer`，从 `spotLight` 投射到幕布生成 2D 影子（Sprite + BoxCollider2D + Tag + 缩放 + 透明度）；同时负责运行时公鸡预制体生成/销毁；含大量编辑器 Gizmo 绘制。
- **重要成员**：`database`（10）、`curtain`/`parent`/`offset`/`spotLight`/`curtainLayer`/`initialRot`（13-18）、`enableShadowAlpha` 等透明度参数（22-29）、`playerPre`/`birthPoint`/`playerPosOffSet`（33-37）、`shadows: Dictionary<GameObject, GameObject>`（40，影子→皮影）、`spawnedPlayer`（42）、`OnEnable/OnDisable`（44-53，订阅 `ChangeCamera`）、`OnChangeCamera`（55-67）、`SpawnPlayer`/`ClearPlayer`（69-86）、`Generate()`（88-123，`FindObjectsByType<Renderer>`）、`IsNameMatch()`（125-131，`Contains` 子串匹配）、`Create2DItem()`（133-166）、`Clear()`（168-180）、`GetShadowAlpha()`（184-193）、`DrawAlphaRangeGizmo`/`DrawBirthPointGizmo`/`OnDrawGizmos`（195-313，`#if UNITY_EDITOR`）、`ProjectToCurtain()`（315-324，射线投影，`Vector3.zero` 表示失败）、`ApplyCollider()`（327-342）、`GetBoundsCorners()`/`ApplySpriteScale()`（345-408，8 角点投影到幕布平面求包围盒缩放）。
- **Unity 生命周期**：`OnEnable`、`OnDisable`、`OnDrawGizmos`（`#if UNITY_EDITOR`）；无 `Update`。
- **依赖 / 被依赖**：`MatSprite_SO`/`MaterialSpritePair`、`EventCenter`、`UnityEngine` 物理/渲染；被 `EventCenter.ChangeCamera` 驱动；生成公鸡实例间接引入 `playerMove`。
- **输入 / 输出**：输入 = 场景 3D 物体 + 灯光/幕布 + SO 配置 + `ChangeCamera(bool)`；输出 = 新增/销毁 2D 影子 GameObject 与公鸡 GameObject。
- **名实一致**：**不一致**——文件名 `CreatShadow`（拼写亦非 Create）只覆盖一半职责，实际上还承担"公鸡出生/销毁"与"编辑器投影/出生点可视化"。

#### 18. `Assets/Scripts/Presentation/playerMove.cs`
- **模块 / 类型**：M6，`playerMove : MonoBehaviour, ISceneRoot, IPhysicsTicked`
- **核心职责**：幕前公鸡的 2D 平台移动：地面射线检测、镜像方向输入、跳跃、朝向翻转、速度写入、出屏/坠落重置以及碰门换关。
- **重要成员**：`Order => SceneOrder.Player`（9）、`OnEnable/OnDisable`（11-12）、`Attach()` 空（14）、`rb`/`anm`（16-17）、`moveV`/`jumpV`/`isGrounded`/`rayDistance`/`groundLayer`/`rayOffset`（19-31）、`OnTriggerEnter2D`/`OnCollisionEnter2D`（36-46，Tag=="Door"）、`TryEnterDoor()`（48-56）、`Start()`（58-91，按名字 `"screenCamera"` 找相机、按 `"Ground"` 设层、取组件、初始化动画）、`FixedTick()`（93-100）、`CheckGrounded()`（102-116）、`CheckInput()`（118-136）、`HandleFlip()`（138-154）、`HandleVelocity()`（156-171）、`CheckOutOfScreen()`（174-195）、`OnDrawGizmos`（197-229，`#if UNITY_EDITOR`）。
- **Unity 生命周期**：`OnEnable`、`OnDisable`、`Start`、`FixedTick`（由 GameRoot.FixedUpdate 调用）、`OnTriggerEnter2D`、`OnCollisionEnter2D`、`OnDrawGizmos`。
- **依赖 / 被依赖**：`GameRoot`（RequestNextLevel）、`ISceneRoot`/`IPhysicsTicked`、`InputSnapshot`、`EventCenter`；挂于 `Assets/Resources/prefabs/rooster.prefab`，由 `CreatShadow.SpawnPlayer()` 实例化（77）。
- **输入 / 输出**：输入 = `InputSnapshot`（Move/JumpPressed）+ 2D 物理碰撞/射线；输出 = `Rigidbody2D.linearVelocity`、`Animator` bool、transform 位置/缩放、换关请求与 `InputEnabledChanged(false)`。
- **名实一致**：**部分不一致**——不仅管移动，还含碰撞换关、相机查找与出屏恢复；类名小写 `playerMove` 亦不符合 C# 命名惯例（风格问题）。

### M7 UI 与编辑器工具

#### 19. `Assets/Scripts/Presentation/UI/CastIconList.cs`
- **模块 / 类型**：M7，`CastIconList : MonoBehaviour`
- **核心职责**：按 `CastSpawn_SO` 在 Content 节点下生成皮影图标按钮（名字设为索引字符串）、设置图标 Sprite 与 `CastIconButton` 参数；重建时按 tag 清理旧图标。
- **重要成员**：`config`/`iconPrefab`/`iconTag`（16-22）、`Start()`（24-27，调 `Rebuild()`）、`Rebuild()`（29-75）、`OnEnable/OnDisable`（77-85，订阅 `SpawnCastByIndex`）、`OnSpawned(int)`（89-92，**空方法体**）。
- **Unity 生命周期**：`Start`、`OnEnable`、`OnDisable`。
- **依赖 / 被依赖**：`CastSpawn_SO`/`CastSpawnPair`、`EventCenter`、`CastIconButton`、`UnityEngine.UI.Image`；挂于各关 `Content` 节点。
- **输入 / 输出**：输入 = `CastSpawn_SO`；输出 = 图标 GameObject（子节点名 `i.ToString()`、tag=`icon`、`hideOnClick=true`）。
- **名实一致**：一致，但保留了一个空事件订阅与已过时的消费注释。

#### 20. `Assets/Scripts/Presentation/UI/CastIconButton.cs`
- **模块 / 类型**：M7，`CastIconButton : MonoBehaviour`
- **核心职责**：图标按钮点击处理：解析自身名字（或 `fixedIndex`）为配置索引，发 `SpawnCastByIndex(index)`，可选隐藏自身。
- **重要成员**：`nameIsIndex = true`（14）、`hideOnClick = false`（17）、`fixedIndex = 0`（20）、`OnClicked()`（22-35）。
- **Unity 生命周期**：无（由 `CastIcon.prefab` 的 `Button.onClick` UnityEvent 绑定 `OnClicked`，见 `CastIcon.prefab:124-126`）。
- **依赖 / 被依赖**：`EventCenter`；由 `CastIconList.Rebuild()` 配置参数（58-63）。
- **输入 / 输出**：输入 = UI 点击与 GameObject 名称；输出 = `EventCenter.CallSpawnCastByIndex(int)` + 可选 `SetActive(false)`。
- **名实一致**：一致。

#### 21. `Assets/Scripts/Presentation/UI/CastSpawner.cs`
- **模块 / 类型**：M7，`CastSpawner : MonoBehaviour`
- **核心职责**：监听 `SpawnCastByIndex`，按配置实例化皮影 prefab 到 `spawnParent`，设置名字/缩放/位置/Tag，并 configure 其 `Movable` 边界与开关。
- **重要成员**：`config`/`spawnParent`（14-17）、`OnEnable/OnDisable`（19-27）、`OnSpawnRequested(int)`（29-70，含越界/空 prefab 校验、`Instantiate` 49、`Movable` 字段写入 57-69）。
- **Unity 生命周期**：`OnEnable`、`OnDisable`。
- **依赖 / 被依赖**：`CastSpawn_SO`、`Movable`、`EventCenter`；挂于各关 `CastSpawner` 节点。
- **输入 / 输出**：输入 = `SpawnCastByIndex(int)` + `CastSpawn_SO`；输出 = 新增皮影 GameObject（含 `Movable` 配置）。
- **名实一致**：一致；是 UI 索引到场景实体的转换点。

#### 22. `Assets/Scripts/Presentation/UI/DialogueUI.cs`
- **模块 / 类型**：M7，`DialogueUI : MonoBehaviour, ISceneRoot, IRenderTicked`
- **核心职责**：开场对话逐字显示、点击/空格推进（先补全当前句，再切下一句），结束时恢复输入并发布 `DialogueFinished`。
- **重要成员**：`Order => SceneOrder.Entry`（11）、`OnEnable/OnDisable`（13-14）、`dialogue`/`textComponent`/`dialogueRoot`/`charsPerSecond`（17-27）、`_textProperty`/`_textTarget`/`_attached`/`_finished` 等状态（29-37）、`Attach()`（39-67，幂等守卫 + 禁用输入 + 找文本组件）、`RenderTick()`（69-86）、`Advance()`（88-106）、`StartSentence()`（108-115）、`NextNonEmpty()`（117-124）、`Finish()`（126-132）、`SetText()`（134-138）、`FindTextComponent()`（141-156，反射探测可写 `string text` 属性以兼容 TMP 与 UGUI Text）。
- **Unity 生命周期**：`OnEnable`、`OnDisable`；`Attach`/`RenderTick` 由 `GameRoot` 驱动。
- **依赖 / 被依赖**：`Dialogue_SO`、`GameRoot`、`ISceneRoot`/`IRenderTicked`、`InputSnapshot`、`EventCenter`；`DialogueFinished` → `SpawnMenuControl`。
- **输入 / 输出**：输入 = `Dialogue_SO.sentences` + `InputSnapshot.SubmitPressed` + `deltaTime`；输出 = 文本组件 `text`、根节点 SetActive、`InputEnabledChanged`、`DialogueFinished`。
- **名实一致**：一致；是 UI 类但实现了 `ISceneRoot`，通过 `GameRoot` 统一驱动而非自建 `Update`。

#### 23. `Assets/Scripts/Presentation/UI/SpawnMenuControl.cs`
- **模块 / 类型**：M7，`SpawnMenuControl : MonoBehaviour`
- **核心职责**：按"相机视角 + 对话是否结束 + 主相机是否启用"三个条件控制生成菜单显隐。
- **重要成员**：`spawnMenu`/`mainCamera`（14/17）、`OnEnable/OnDisable`（19-29，订阅 `ChangeCamera` 与 `DialogueFinished`）、`_inScreenView`/`_inDialogue`（31-32）、`Start()`（34-40，用 `FindFirstObjectByType<DialogueUI>(FindObjectsInactive.Include)` 初始化对话状态）、`OnChangeCamera()`（42-47）、`OnDialogueFinished()`（49-53）、`Apply()`（55-61）。
- **Unity 生命周期**：`Start`、`OnEnable`、`OnDisable`。
- **依赖 / 被依赖**：`EventCenter`、`DialogueUI`（类型查找）；挂于各关 `Canvas`。
- **输入 / 输出**：输入 = 两个事件 + `mainCamera.enabled`；输出 = `spawnMenu.SetActive(bool)`。
- **名实一致**：一致。

#### 24. `Assets/Scripts/Editor/TagSelectorDrawer.cs`
- **模块 / 类型**：M7 / Editor 工具，`TagSelectorDrawer : PropertyDrawer`（**全局命名空间，无 namespace**）
- **核心职责**：把 `[TagSelector]` 标注的 string 字段绘制成 Unity Tag 下拉菜单（含 Untagged 与自定义 Tag），非 string 字段显示错误提示。
- **重要成员**：`[CustomPropertyDrawer(typeof(TagSelectorAttribute))]`（9）、`OnGUI()`（12-23，`EditorGUI.TagField`）。
- **Unity 生命周期**：`OnGUI`（编辑器绘制回调）。
- **依赖 / 被依赖**：`Unfinished.Data.TagSelectorAttribute`、`UnityEditor`；由 Unity Inspector 为 `MatSprite_SO.MaterialSpritePair.tag` 自动调用。
- **输入 / 输出**：输入 = `SerializedProperty`；输出 = 写回 `property.stringValue`。
- **名实一致**：一致；是只读绘制工具，未改场景/预制体，符合 `AGENTS.md` §3 对 Editor 脚本的限制。

---

## 4. 脚本覆盖统计

| 类别 | 数量 | 明细 |
| --- | --- | --- |
| 已逐行分析 | **24 / 24** | 见上表 1~24 |
| 未分析文件 | **0** | 全部 `Assets/**/*.cs` 已覆盖 |
| MonoBehaviour 子类 | 14 | `Singleton<GameRoot>`、`GameRoot`、`SceneTransition`、`TransitionMask`、`CameraController`、`CreatShadow`、`Movable`、`MoveController`、`playerMove`、`CastIconButton`、`CastIconList`、`CastSpawner`、`DialogueUI`、`SpawnMenuControl` |
| 实现 `ISceneRoot` | 4 | `DialogueUI`(Entry)、`playerMove`(Player)、`MoveController`(World)、`CameraController`(Camera) |
| 实现 `IRenderTicked` | 3 | `CameraController`、`MoveController`、`DialogueUI` |
| 实现 `IPhysicsTicked` | 1 | `playerMove` |
| 含 `Update`/`FixedUpdate` | 1 | `GameRoot`（唯一） |
| 自动生成 | 1 | `Generated/InputSys.cs`（禁改，未使用） |
