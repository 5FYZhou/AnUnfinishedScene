# LogicCore 开发指南

## 定位与构建

`LogicCore` 是共享游戏规则层，独立于 Unity 与 OpenGL，输出程序集 `LogicCore.dll` 供两个表现层使用。

| 配置项 | 值 | 说明 |
|---|---|---|
| 目标框架 | `netstandard2.1` | Unity 支持 .NET Standard 2.1，但不能直接引用 net8.0 程序集 |
| C# 语言版本 | `latest` | 支持 `new()` 目标类型推断等新语法 |
| 隐式 using | `enable` | 简化 `System` 等命名空间 |
| 可空引用 | `disable` | 与现有代码风格一致 |
| 输出路径 | `../UnityProject/Assets/Plugins/` | 编译即部署到 Unity 插件目录 |
| 调试符号 / deps.json | 关闭 | 避免 Unity 导入无关产物 |

编译：

```bash
dotnet build D:/UnityProjects/AnUnfinishedScene/LogicCore/LogicCore.csproj -c Release
```

## 模块清单

| 目录 | 职责 | 关键类型 |
|---|---|---|
| `Actor/` | 玩家规则、物理与显隐接口 | `PlayerLogic`、`PlayerInputContext`、`PlayerOutput`、`IMoveMotor`、`IPlayerView` |
| `CameraMotion/` | 相机运动规则 | `CameraLogic` |
| `CreatShadow/` | 影子生成、投影数学与执行端接口 | `ShadowLogic`、`ShadowProjectionData`、`ShadowProjectionMath`、`IShadowView` |
| `Data/` | 纯 C# 配置与数据表 | 见 `DataContract.md` |
| `Game/` | 游戏状态机 | `GameManager` |
| `Input/` | 输入快照 | `InputSnapshot` |
| `MovableCaster/` | 可移动皮影规则 | `CasterMoveLogic`、`CasterMoveData`、`IMovableCasterView` |
| `UI/` | 对话、UI 逻辑与视图接口 | `DialogueLogic`、`UILogic`、`IUIView` |
| 根目录 | 全局状态、事件、命名约定 | `GameState`、`EventCenter`、`SceneName` |

## 输入输出契约

### 输入

`InputSnapshot`（`Unfinished.Logic`）由表现层每帧采集并填入：

| 字段 | 类型 | 含义 |
|---|---|---|
| `Move` | `System.Numerics.Vector2` | 移动方向 |
| `JumpPressed` | `bool` | 跳跃按下 |
| `TabPressed` | `bool` | Tab 切换 |
| `PointerPressed` | `bool` | 指针点击 |
| `PointerPosition` | `Vector2` | 指针位置 |
| `ForwardHeld` / `BackHeld` | `bool` | 前进 / 后退长按 |
| `SubmitPressed` | `bool` | 确认键按下 |

`PlayerInputContext`（`Unfinished.Logic.Actor`）在单步计算时补充时间与观测事实：`DeltaTime`、`Input`、`IsGrounded`、`OutOfScreen`、`DoorTouched`。

### 输出

`PlayerOutput`（`Unfinished.Logic.Actor`）返回逻辑层判定结果：`IsJumping`、`IsMoving`、`Facing`、`ResetRequested`、`DoorTouched`。

其余输出通过表现层接口下发，例如 `IShadowView.ApplyProjection(in ShadowProjectionOutput)`、`IMovableCasterView.ApplyMove(in CasterMove)`、`IUIView.SetSpawnMenu(bool)`。

## 表现层接口（依赖倒置）

`LogicCore` 只定义接口，具体实现由 Unity / OpenGL 各自提供：

| 接口 | 职责 |
|---|---|
| `IMoveMotor` | `SampleGround()`、`SetVelocityX/Y/Vector2`、`SetPhysicsEnabled(bool)` |
| `IPlayerView` | `SetActive(bool)` 控制玩家显隐 |
| `IShadowView` | `Show()` / `Hide()`、`TryGetNextProjectionInput` 采集输入、`ApplyProjection` 应用结果 |
| `IMovableCasterView` | `TryPickCaster` 拾取、`ApplySelection`、`ApplyMove` |
| `IUIView` | `SetSpawnMenu(bool)`、`SetDialoguePanel(bool)` |

新增表现能力时，先在 `LogicCore` 定义最小接口，再由两个表现层分别实现；禁止从接口反向引用具体引擎类型。

## 状态与事件

- `GameState`：`None`、`Menu`、`Dialogue`、`Backstage`、`CameraSwitching`、`Frontstage`、`Paused`、`Exit`。
- `GameManager`：维护基础状态 `BaseState` 与 `Paused` 覆盖栈，`CurrentState` 返回当前有效状态，状态变化时通过 `EventCenter.CallGameStateChanged` 广播。
- `EventCenter.GameStateChanged`：事件参数 `(GameState, GameStateFlags)`，`GameStateFlags` 含 `GameplayInputEnabled`、`SubmitEnabled`、`IsPaused`，表现层据此控制输入与 UI。
- `SceneName`：统一处理 `Level_正整数` 场景名的拼接、校验与 id 解析，禁止在表现层自行拼字符串。
- `CameraLogic.Interpolate`：直接使用 `System.Numerics.Vector3.Lerp` 与 `Quaternion.Slerp`（含最短路径符号翻转），表现层无需自行实现插值。

## 编码约束

必须遵守：

1. 不使用 `UnityEngine`、`Silk.NET`、OpenGL API、`MonoBehaviour`、`ScriptableObject`。
2. 数学与颜色类型统一使用 `System.Numerics`：`Vector2`、`Vector3`、`Quaternion`、`Vector4`；`LogicCore/Data` 不再自定义向量、四元数或颜色结构。表现层负责与 Unity `Vector3`/`Quaternion`/`Color` 或 Silk.NET 类型逐分量互转（Unity 侧用 `using Numerics = System.Numerics;` 别名避免与 `UnityEngine` 同名类型冲突）。
3. 不引入 net8.0 专属 API，目标框架为 `netstandard2.1`。
4. 共享规则与数据表只在此处实现，表现层不复制逻辑。
5. 新增公开类型放在 `Unfinished.Logic.*` 或 `Unfinished.Data` 命名空间，保持与现有 Unity 表现层 `using` 一致。

## Unity 衔接核对

Unity 表现层通过 `using Numerics = System.Numerics;` 别名区分同名类型，逐分量互转：

| 契约字段 | Unity 侧使用处 | 转换方式 |
|---|---|---|
| `CameraPose.Position`（`Numerics.Vector3`） | `CameraController.ApplyPose` / `ToPose` | `new Vector3(p.X, p.Y, p.Z)` ↔ `new Numerics.Vector3(tf.position.x, tf.position.y, tf.position.z)` |
| `CameraPose.Rotation`（`Numerics.Quaternion`） | `CameraController.ApplyPose` / `ToPose` | `new Quaternion(r.X, r.Y, r.Z, r.W)` ↔ `new Numerics.Quaternion(tf.rotation.x, tf.rotation.y, tf.rotation.z, tf.rotation.w)`；两者构造参数顺序均为 `x, y, z, w` |
| `CasterSelection.HighlightColor`（`Numerics.Vector4`） | `CasterMoveController.TryPaintHighlight` | `new Color(rgba.X, rgba.Y, rgba.Z, rgba.W)`；`X/Y/Z/W` 对应 `R/G/B/A`，取值 `0~1` |
| `CastPlacementEntry.LocalScale` / `LocalPosition`（`Numerics.Vector3`） | `CastPlacementUI.PlaceCast` | `new Vector3(entry.LocalScale.X, entry.LocalScale.Y, entry.LocalScale.Z)` |
| `CasterMove.Delta`（`Numerics.Vector3`） | `CasterMoveController.ApplyMove` | `new Vector3(move.Delta.X, move.Delta.Y, move.Delta.Z)` |
| `InputSnapshot` / `IMoveMotor` / `IShadowView` | `InputProvider` / `MoveMotor` / `CreatShadow` | 已使用 `Numerics` 别名，无需改动 |

## 改动与发布流程

1. 在 VS 中打开 `LogicCore/LogicCore.csproj`，修改源码。
2. 编译 `Release`，确认 0 错误；产物自动覆盖 `UnityProject/Assets/Plugins/LogicCore.dll`。
3. 如影响 OpenGL 表现层，运行：
   ```bash
   dotnet build D:/UnityProjects/AnUnfinishedScene/OpenGLProject/Graphics_Game.sln -c Release
   ```
4. 重开或刷新 Unity 以加载新 DLL。
5. 提交源码 + DLL（+ Unity 重新生成的 `.meta`，如有）。
6. 若改动来自 `main` 上同伴的逻辑修改，先在 `FY/refactor` 合并 `main`，再迁移到 `LogicCore`，避免规则分叉。

## 独立测试

由于 `LogicCore` 不依赖任何引擎，可以直接新建 `net8.0` 测试工程引用 `LogicCore.csproj`，对 `PlayerLogic`、`GameManager`、`ShadowProjectionMath`、`SceneName` 等做纯单元测试，无需启动 Unity 或 OpenGL 窗口。
