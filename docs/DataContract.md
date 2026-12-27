# 共享数据契约

`LogicCore/Data/` 中的类型是两个表现层共同遵守的数据契约，全部为纯 C# 结构或静态表，命名空间统一为 `Unfinished.Data`。表现层不得另定义同义数据结构。

## 基础值类型

`LogicCore/Data` **不再自定义向量、四元数或颜色结构**，统一使用 .NET 标准 `System.Numerics` 值类型，保证 Unity 与 OpenGL 两套表现层用同一套数学类型：

| 类型 | 字段 | 用途 |
|---|---|---|
| `System.Numerics.Vector3` | `X`, `Y`, `Z`（`float`） | 位置、缩放、位移、边界（`CameraPose.Position`、`CastPlacementEntry.LocalScale`/`LocalPosition`、`CasterMoveConfig.MinOffset`/`MaxOffset`、`CasterMove.Delta` 等） |
| `System.Numerics.Quaternion` | `X`, `Y`, `Z`, `W`（`float`） | 旋转（`CameraPose.Rotation`），构造参数顺序为 `x, y, z, w`，与 Unity `Quaternion` 一致 |
| `System.Numerics.Vector4` | `X`, `Y`, `Z`, `W`（`float`） | 四通道颜色（`CasterMoveConfig.HighlightColor`、`CasterSelection.HighlightColor`），`X/Y/Z/W` 对应 `R/G/B/A`，取值 `0~1` |
| `System.Numerics.Vector2` | `X`, `Y`（`float`） | 二维输入与指针坐标（`InputSnapshot`、`IMovableCasterView`） |

`CameraLogic` 的位置与旋转插值直接使用 `Vector3.Lerp` 与 `Quaternion.Slerp`，不再自行实现四元数插值。

## 配置与数据表

| 文件 | 类型 | 内容 |
|---|---|---|
| `PlayerConfig.cs` | `readonly struct PlayerConfig` | `MoveSpeed`、`JumpSpeed`（单位/秒；0 表示不移动 / 不跳） |
| `CameraFlightConfig.cs` | `CameraPose`、`CameraFrame`、`CameraFlightConfig`、`CameraFlightDefaults` | 相机飞行/切换相关纯数据；`CameraPose` 含 `Vector3 Position` 与 `Quaternion Rotation` |
| `CastPlacementConfig.cs` | `CastPlacementEntry`、`CastPlacementTable` | 按关卡写死的皮影放置表：`CastId`、`Vector3 LocalScale`、`Vector3 LocalPosition`、`Tag` |
| `CasterMoveConfig.cs` | `CasterMoveConfig`、`CasterMoveTable` | 可移动皮影相对初始位置的边界 `Vector3 MinOffset`/`MaxOffset`、`Speed`、`Vector4 HighlightColor`（默认 `DefaultHighlight`） |
| `DialogueConfig.cs` | `DialogueConfig`、`DialogueTable` | 单关对话句子 `Sentences`、逐字节奏 `CharsPerSecond`（默认 30） |
| `ShadowMapping.cs` | `ShadowMapping`、`ShadowMappings` | 按关卡写死的影子映射：`CasterId`、`SpriteId`、`OrderInLayer`、`IsTrigger`、`Tag` |

所有结构体为 `readonly struct`，通过构造函数初始化；关卡数据表为 `static` 类，按 `levelId` 查询，非法 id 返回安全空值。

## Unity 侧 ScriptableObject 适配

以下 3 个文件**不进入 LogicCore**，保留在 `UnityProject/Assets/Scripts/Data/`，属于 Unity 表现层配置入口：

| SO 类型 | 对应纯数据 | 适配方式 |
|---|---|---|
| `PlayerConfig_SO` | `PlayerConfig` | 已提供 `ToConfig()`：`new PlayerConfig(moveSpeed, jumpSpeed)` |
| `CastSpawn_SO` | 无（纯 Unity 资产引用） | `List<CastSpawnPair>`，含 `GameObject prefab` 与 `Sprite sprite` |
| `MatSprite_SO` | 无（纯 Unity 资产引用） | `List<MaterialSpritePair>`，含 `name` 与 `Sprite sprite` |

适配原则：
- Unity 编辑器中可编辑的值（速度、边界、颜色等）由 SO 持有，运行时通过 `ToConfig()` 或等价转换方法构造纯数据传入 LogicCore。
- SO 中涉及 `GameObject`、`Sprite`、`Material` 等 Unity 资产引用的字段留在表现层，LogicCore 只用字符串 id（如 `CastId`、`SpriteId`）与其对应。
- `Unfinished.Data.asmdef` 继续存在于 Unity 侧，仅编译这 3 个 SO；由于 `overrideReferences: false`，它自动引用 `Assets/Plugins/LogicCore.dll` 中的同名命名空间纯数据类型。

## 契约变更规则

1. **新增字段**：在 `LogicCore/Data` 的对应结构中添加 `readonly` 字段并扩展构造函数，保留旧构造函数重载（委托给新构造函数并填默认值），减少表现层改动面。
2. **破坏性变更**（改名、改类型、删字段）：需同步检查 `UnityProject/Assets/Scripts/Presentation` 与 `OpenGLProject/Graphics_Game`，两边一起改并在同一提交内完成。
3. **Unity SO 新增可编辑项**：先在 `LogicCore/Data` 定义纯数据字段，再在 SO 加字段并更新 `ToConfig()`，最后重新编译 `LogicCore.dll`。
4. **发布同步**：契约变更必须重新生成并提交 `UnityProject/Assets/Plugins/LogicCore.dll`，否则 Unity 侧运行的仍是旧契约。
5. **命名约定**：关卡 id、场景名统一走 `LogicCore/SceneName.cs`；皮影 id、图片 id 使用字符串标识，不在契约中携带引擎对象。

## 单位与坐标约定

| 项 | 约定 |
|---|---|
| 速度 | 单位/秒（`float`） |
| 时间步长 | 秒（`DeltaTime`） |
| 颜色通道 | `0~1`，由 `System.Numerics.Vector4` 表达，`X/Y/Z/W` 对应 `R/G/B/A`；Unity 侧转 `Color` 时按 `new Color(v.X, v.Y, v.Z, v.W)` |
| 坐标与旋转 | 由 `System.Numerics.Vector2`/`Vector3`/`Quaternion` 表达，轴含义以现有 Unity 2D 场景为准；Unity 侧通过 `Numerics` 别名逐分量与 `UnityEngine.Vector3`/`Quaternion` 互转，OpenGL 侧可直接复用 |
| 层级顺序 | `OrderInLayer`（`int`），仅用于渲染排序，逻辑层不解释其引擎语义 |
