# Design_Review — 软件设计质量评估与问题证据

> **已封印（2026-12-23）**：本文为当日现状快照，内容不再修改。

> 事实依据：全部 24 个 `.cs`（逐行）、6 个 `.asmdef`、3 个 `.unity`、31 个 `.prefab`、9 个 `.asset`、`ProjectSettings/TagManager.asset`、`ProjectSettings/EditorBuildSettings.asset`、`AGENTS.md`、`Tools/compile-gate.json`。
> 评估立场：以实际代码为唯一事实依据；不为了套用 SOLID 或设计模式而主张拆分；保留当前已经合理的设计。
> 本次为只读分析，未修改任何现有代码、场景、资源或项目结构。

---

## 1. 总体结论

本项目已具备一套**清晰且经过刻意设计的运行时骨架**：唯一 `GameRoot` 单例 + 唯一 `Update`/`FixedUpdate` 驱动 + `ISceneRoot`/`IRenderTicked`/`IPhysicsTicked` 契约 + `InputSnapshot` 渲染/物理双快照 + 6 个 asmdef 单向分层 + `compile-gate.ps1`/`comment-lint.ps1` 门禁。这部分质量明显高于普通小体量个人项目，**应保留，不应重构掉**。

主要问题集中在三处：
1. **配置数据漂移（已确认功能缺陷）**：`Level_2`/`Level_3` 的 `CastIconList.config` 与 `CastSpawner.config` 指向不同 SO，导致图标与生成物错位、越界。
2. **全局状态与事件语义混杂**：`EventCenter` 静态总线承担"事实"与"命令"双重角色；`InputEnabledChanged` 由 3 处写入、无单一所有者；`ChangeCamera` 同时驱动影子生成、公鸡出生与菜单显隐。
3. **表现层若干大类职责堆叠与文档漂移**：`CreatShadow`（411 行）混杂影子投影/公鸡出生/Gizmo；`playerMove` 混杂 2D 移动/换关/相机查找；`AGENTS.md` 中多处描述与当前代码不一致。

**原则速览**（详细证据见 §2~§6）：

| 维度 | 结论 | 一句话依据 |
| --- | --- | --- |
| SRP | 部分符合 | 骨架类清晰；`CreatShadow`、`playerMove`、`CastSpawner` 存在多重职责 |
| OCP | 部分符合 | 接口驱动帧扩展性好；新增 UI/玩法仍需改 `EventCenter` 与场景配置 |
| LSP | 基本符合 | 无破坏性继承；`Singleton<T>` 派生仅 `GameRoot`，替换安全 |
| ISP | 符合 | `ISceneRoot`/`IRenderTicked`/`IPhysicsTicked` 拆分合理，无胖接口 |
| DIP | 部分符合 | 驱动层依赖接口与快照；业务类间仍大量直接引用具体组件与静态事件 |
| 模块化与耦合 | 基本可控 | 程序集无循环依赖；`EventCenter` 与 `GameRoot` 为双枢纽，事件语义耦合偏高 |
| 内聚与封装 | 偏弱 | `Movable` 全 public 字段被跨类写入；`playerMove` 状态位分散 |
| 可维护性 | 中等 | 门禁与注释纪律好；配置漂移、文档过期、硬编码字符串为主要隐患 |
| Unity 特有问题 | 中等偏好 | 驱动/生命周期/订阅配对做得好；对象查找、协程时间源、跨类 Transform 写入需收敛 |

---

## 2. SOLID 逐项评估

### 2.1 SRP（单一职责原则）— 部分符合

**符合的部分**：
- `GameRoot` 只做注册、装配与帧分发，不写业务逻辑（`GameRoot.cs:14-134`）；
- `SceneTransition` 只管换场流程，`TransitionMask` 只管黑幕淡入淡出；
- `InputProvider` 只管采样与快照生成；`InputSnapshot`、`SceneName`、3 个 SO 都是单一职责；
- `ISceneRoot.cs` 中的接口各自单一。

**不符合的部分（有代码证据）**：
- `CreatShadow.cs`（411 行）同时承担：① 按 `MatSprite_SO` 名称匹配并投影生成 2D 影子（`Generate` 88-123、`Create2DItem` 133-166、`ApplySpriteScale` 363-408）；② 运行时生成/销毁公鸡玩家（`SpawnPlayer`/`ClearPlayer` 69-86）；③ 碰撞体与 Tag 设置（`ApplyCollider` 327-342）；④ 编辑器投影/出生点/透明度 Gizmo（`OnDrawGizmos` 195-313）。其中 ①② 是两个独立玩法功能，只是恰好都由 `ChangeCamera` 事件触发。
- `playerMove.cs` 同时承担：2D 移动/跳跃/动画（93-195）、门触发换关（36-56）、幕前相机查找（58-71）、出屏恢复（174-195）、编辑器 Gizmo（197-229）。
- `CastSpawner.cs` 既生成 prefab（49-55），又负责配置被生成物的 `Movable` 6 个边界与开关（57-69）。

### 2.2 OCP（开闭原则）— 部分符合

**符合**：新增渲染帧/物理帧行为只需实现 `ISceneRoot` + `IRenderTicked`/`IPhysicsTicked` 并在 `OnEnable` 注册（`GameRoot.cs:50-56,76-79,94-97`），无需改 `GameRoot`；新增配置条目通过 SO 资产即可生效，`CastIconList.Rebuild()` 按 `config.casts.Count` 动态生成（`CastIconList.cs:50-74`）。

**不足**：
- 新增一种事件需要在 `EventCenter.cs` 中新增 event + `CallXxx` 方法，并在发布/订阅方同时修改（静态总线本身是集中修改点）；
- 新增一种"切视角时要联动的系统"需在 `CameraController` 发出的 `ChangeCamera` 上挂新订阅，但这属于合理的事件扩展，不算硬伤；
- `DialogueUI.FindTextComponent()` 用反射探测 `text` 属性兼容 TMP/UGUI（`DialogueUI.cs:141-156`），是为兼容而做的运行时分支，若新增第三种文本组件类型仍可工作，但缺少编译期契约。

### 2.3 LSP（里氏替换原则）— 基本符合

- 全工程仅 `GameRoot : Singleton<GameRoot>` 一处泛型继承，且基类虚方法 `Awake` 被正确 `base.Awake()` 调用并处理重复实例（`GameRoot.cs:20-29`），未破坏基类契约；
- 4 个 `ISceneRoot` 实现者均满足 `Attach()` 幂等契约（`DialogueUI.cs:39-42` 有 `_attached` 守卫；其余三个是空实现，天然幂等）；
- 无违反替换原则的 `NotImplementedException` 或空实现"伪实现"接口（空 `Attach()` 属于设计上无需装配的表现组件，语义上可接受）。

### 2.4 ISP（接口隔离原则）— 符合

`ISceneRoot.cs:21-39` 将"注册/装配"、"渲染帧驱动"、"物理帧驱动"拆成三个接口，组件按需实现（如 `playerMove` 只实现 `IPhysicsTicked`，不实现 `IRenderTicked`），没有强迫实现者提供用不到的方法。这是本工程最值得保留的设计之一。

### 2.5 DIP（依赖倒置原则）— 部分符合

**符合**：`GameRoot` 依赖 `ISceneRoot`/`IRenderTicked`/`IPhysicsTicked` 抽象，而非具体 `CameraController`/`playerMove`；`InputSnapshot` 作为不可变值类型在层间传递；`DialogueUI` 通过反射属性而非直接依赖 `TMPro.TMP_Text`/`UnityEngine.UI.Text` 类型（虽然方式偏动态）。

**不足**：
- `MoveController` 直接依赖具体 `Movable`（`MoveController.cs:27,54`），`CastSpawner` 直接 `GetComponent<Movable>()` 并写 7 个字段（`CastSpawner.cs:57-69`）；
- `playerMove` 直接依赖 `GameRoot.Instance`（`playerMove.cs:50`）与 `EventCenter`；
- `SpawnMenuControl` 直接按类型查找 `DialogueUI`（`SpawnMenuControl.cs:38`），同时通过 `EventCenter.DialogueFinished` 间接依赖它；
- 由于目前规模很小（23 个手写脚本），这些直接引用**尚未构成必须抽象化的痛点**，不宜为 DIP 强行引入接口层。

---

## 3. 模块化与耦合

- **程序集边界**：6 个 asmdef 依赖图为 DAG，无循环依赖（见 `Dependency_Analysis.md` §6.1）。`compile-gate.json` 的 `guardAllow` 与 `warningBaseline` 均为空表，说明边界守卫零放行、零存量警告。
- **模块职责**：M1 驱动骨架、M2 输入、M4 数据、M7 UI 边界较清晰；M5（幕后摆放）与 M6（影子/玩家）之间的边界被 `ChangeCamera` + `CreatShadow.SpawnPlayer()` 打通。
- **不合理依赖 / 过多跨模块访问**：
  - `EventCenter` 一处被 9 个脚本使用，6 组事件中 2 组完全死代码（`GetKey`、`TouchDoor`），`ChangeCamera` 把相机表现与影子/公鸡/菜单三种不同系统绑在同一布尔信号上；
  - `InputEnabledChanged` 被 3 处发布（`DialogueUI.cs:57,130`、`playerMove.cs:52`），无所有权分层；
  - `GameRoot` 与 `playerMove` 构成运行期双向交互（`playerMove` 注册到 `GameRoot` 又调用 `GameRoot.Instance.RequestNextLevel()`），但通过接口解耦了编译期依赖，尚属可接受；
  - `EventCenter` 在 `Logic` 层，但 `Logic` 层目前只有 3 个纯静态/数据结构文件，**没有实际游戏逻辑状态机**；真正的玩法逻辑全在 `Presentation` 的 MonoBehaviours 中（`playerMove`、`MoveController`、`CreatShadow`）。`AGENTS.md` §2 宣称的 `Presentation → Logic → Data → Foundation` 四层架构中，`Logic` 层目前是"空壳"，属于架构意图与实现之间的落差，而非代码违规。

---

## 4. 内聚与封装

- **内聚较好**：`GameRoot`、`SceneTransition`、`TransitionMask`、`InputProvider`、`SceneName`、`DialogueUI`、`CastIconButton`、`CastIconList`、`TagSelectorDrawer` 成员围绕单一职责组织。
- **内聚偏弱**：`CreatShadow`（字段 10-37 分为"生成设置/影子透明度/公鸡出生"三组，已用 `[Header]` 分组但仍在同一类）、`playerMove`（移动状态 + 换关 + 相机查找）。
- **不合理的 public 成员**：
  - `Movable.cs:10-20`：`maxUp/maxDown/maxLeft/maxRight/maxForward/maxBackward`、`highlightColor`、`MOVABLE` 全部为 public 字段，无 `[Min]` 约束或范围校验；`InitPos` 带 public setter（26），被 `CastSpawner.cs:68` 从外部覆写；
  - `playerMove.cs:27`：`public bool isGrounded = false;` 全工程无外部读取，仅内部在 `CheckGrounded()` 写、Gizmo 使用局部 `grounded` 变量；`moveV`/`jumpV` 为 public `Vector2`，但分别只用 `.x` 与 `.y`；
  - `CreatShadow.cs:10-37`：大量 `[SerializeField]` 以外的 public 字段（Unity Inspector 约定可接受，但也可改为 `[SerializeField] private`）。
- **数据被多类随意修改**：`Movable` 的状态由 3 个类共同读写（`Movable.Awake`、`CastSpawner`、`MoveController`）；`EventCenter.InputEnabledChanged` 由 3 处写入同一全局开关；`CameraController` 的 `mainStartPos`/`mainStartRot` 跨两个协程共享。
- **状态管理分散**：`playerMove` 的 `isjumping`/`jumpNow`/`movingR`/`movingL`/`faceR`/`isGrounded` 在 `Start()`（90）、`CheckGrounded()`（113）、`CheckOutOfScreen()`（188）三处重置；`DialogueUI` 的 `_visibleChars`/`_shownChars` 在 `StartSentence()`（112-113）与 `Advance()`（92-93）两处重置，但封装在同一类内，风险可控。

---

## 5. 可维护性与可扩展性

- **重复代码**：
  - `DialogueUI.Attach()`（59-64）与 `Advance()`（98-103）重复写"检查 `dialogue == null || dialogue.sentences == null || next >= count`"；
  - `playerMove.OnTriggerEnter2D`（36-40）与 `OnCollisionEnter2D`（42-46）重复写 `CompareTag("Door")` → `TryEnterDoor()`（功能上分别覆盖触发器与实体门，可接受）；
  - 3 个关卡场景重复挂载 7 个相同组件并逐项配置字段（见 `Dependency_Analysis.md` §7），已出现字段错位（**D-01**、**D-15**）。
- **硬编码**：
  - 标签字符串 `"Door"`（`playerMove.cs:38,44`）、`"Ground"`（`playerMove.cs:76`、`CreatShadow.cs:143`）、`"icon"`（`CastIconList.cs:22`）、`"Untagged"`（`CastSpawn_SO.cs:34`、`MatSprite_SO.cs:24`、`CreatShadow.cs:332`）——与 `TagManager.asset` 中 `Door`/`Ground`/`icon` 一致，当前有效，但改名无编译期检查；
  - 动画参数名 `"move"`/`"jump"`（`playerMove.cs:54,86,87,114,127,134,189,191,192`）散落 9 处；
  - 相机名 `"screenCamera"`（`playerMove.cs:66`）、材质属性名 `"_BaseColor"`/`"_baseColor"`（`Movable.cs:81-82`）、魔法值 `-8f`（`playerMove.cs:182`）、`0.15f`（`playerMove.cs:108`）、`1000f` 射线长度（`MoveController.cs:52`）、`100f`（`CreatShadow.cs:297,320`）、`SortingOrder = 32760`（`TransitionMask.cs:11`）。
- **过长方法 / 过大类**：`CreatShadow.cs` 411 行（单类最大），`ApplySpriteScale` 46 行（363-408）、`OnDrawGizmos` 42 行（271-312）、`Generate` 36 行（88-123）；`playerMove.cs` 232 行；`InputSys.cs` 1860 行但为自动生成物，不计入。没有出现失控的数百行单方法。
- **复杂条件判断**：`SpawnMenuControl.Apply()`（59）把 3 个条件合并为一个布尔表达式，可读性尚可；`CreatShadow.Generate()` 的双重循环 + 临时旋转改写（100-122）嵌套较深。
- **新增功能时需改动的现有代码范围**：新增"可放置皮影"只需加 SO 条目（好）；新增"幕前/幕后联动系统"需增加 `EventCenter` 事件或订阅 `ChangeCamera`（中）；新增"关卡"需在 Build Settings 加场景并手工复制 7 个组件配置（易出错，见 **D-15**）。
- **错误定位与测试难度**：`AGENTS.md` §1/§9 明确当前**无任何测试**、无 review 流程，仅靠 `compile-gate.ps1` 与 `comment-lint.ps1` 把关；这两个门禁只覆盖编译、分层、驱动入口与注释预算，**不覆盖场景配置一致性与运行时行为**，因此 D-01 这类配置错位门禁完全拦不住。

---

## 6. Unity 特有问题检查

| 检查项 | 现状与证据 | 评价 |
| --- | --- | --- |
| MonoBehaviour 与纯 C# 逻辑划分 | 14 个 MonoBehaviour 全在 `Presentation`；`Logic` 仅 `EventCenter`/`InputSnapshot`/`SceneName` 三个非 Mono 类型；`InputProvider` 是 `Presentation` 中的纯 C# 类 | 边界合规（无 Mono 混入 Logic），但玩法逻辑尚未真正下沉到 Logic，分层意图未完全落地 |
| 生命周期使用 | `Awake` 3 处、`Start` 4 处、`OnEnable`/`OnDisable` 成对 8 处、`Update`/`FixedUpdate` 仅 `GameRoot` 1 处、`OnTrigger/CollisionEnter2D` 2 处、`OnDrawGizmos` 2 处 | 合理；无业务组件私开 `Update`/`FixedUpdate`；`OnEnable/OnDisable` 订阅配对齐全 |
| Update / FixedUpdate 管理 | `GameRoot.cs:66-100` 集中驱动，`RenderTick` 用 `unscaledDeltaTime`、`FixedTick` 用 `fixedDeltaTime`；`InputProvider` 维护渲染/物理双快照 | **设计亮点**；但 `CameraController` 协程自读 `Time.deltaTime`（64/106）绕开了注入时间源（**D-11**） |
| GameObject / Component 依赖 | 大量 Inspector 序列化引用，场景根自行注册 `GameRoot.Instance`；`Singleton<T>.Instance` 懒创建 GameRoot（`Singleton.cs:17-23`） | 可接受；注意 `Instance` getter 有隐式创建副作用（**R-03**） |
| GetComponent / Find 查找 | `Awake`/`Start` 中缓存（`Movable.cs:30,66`、`playerMove.cs:73-74`），符合热路径禁 `GetComponent`；但存在 `FindObjectsByType<Renderer>`（`CreatShadow.cs:98`，每次切视角）、`FindObjectsByType<Camera>` + 名字匹配（`playerMove.cs:63-71`）、`FindObjectsByType<Camera>` 于 `OnDrawGizmos`（`CreatShadow.cs:280`）、`FindFirstObjectByType<DialogueUI>`（`SpawnMenuControl.cs:38`） | 运行时非每帧查找为主，但名称/类型查找脆弱（**D-07**、**D-15**）；编辑器 Gizmo 每帧全场扫描（**U-04**） |
| 事件订阅与取消订阅 | 所有实际订阅在 `OnEnable`/`OnDisable` 成对 `+=`/`-=`；`EventCenter` 为静态类，不随场景卸载自动清空 | 当前配对正确；静态生命周期是潜在风险（**R-06**） |
| 对象销毁与引用生命周期 | `GameRoot.OnDisable` 调 `_inputProvider.Dispose()`；`CreatShadow.Clear()` 销毁影子并 `ClearPlayer()` 销毁公鸡；但 `OnDisable` 只调 `Clear()` 未调 `ClearPlayer()`（49-53）；`TransitionMask` 与 `SceneTransition` 常驻不销毁 | 大体合理，存在非对称清理（**R-04**）与 `_inputProvider` 不重建（**R-02**） |
| 协程 / 异步 / 资源管理 | `CameraController` 2 个协程、`SceneTransition.CoTransition`、`TransitionMask.CoFade*`；无 Addressables/AssetBundle/异步加载；资源由 Inspector 引用与 `Instantiate` 管理，无显式 `Resources.Load`（`Assets/Resources/` 仅放 SO/prefab 供引用） | 协程使用集中且无泄漏通道（组件随场景销毁即停止协程）；但 `isSwitching` 状态无 OnDisable 重置（**R-01** 类风险） |
| 2D/3D 物理混合 | 幕后 3D 射线拾取用 `Physics.Raycast`（`MoveController.cs:52`）、幕前 2D 平台用 `Physics2D.Raycast`（`playerMove.cs:107`）；影子由 `CreatShadow.ApplyCollider` 放到 `Ground` 层（索引 9，`TagManager.asset` 确认），与 `rooster.prefab` 的 `groundLayer.m_Bits=512`（1<<9）一致；幕布层 `Curtain` 索引 6 与 `CreatShadow.curtainLayer.m_Bits=64`（1<<6）一致 | **一致性正确**，是正面事实；3D/2D 双物理系统并存是皮影戏玩法的合理选择 |

---

## 7. 问题清单（含代码证据与九要素）

> 分类口径：
> - **A. 已确认的问题**：由代码或序列化数据直接证明存在。
> - **B. 潜在风险**：结构上存在隐患，但当前未观察到必然触发。
> - **C. 需结合实际运行才能确认**：静态证据不足以判定实际表现。
> - **D. 纯粹风格偏好**：不作为设计缺陷、不计入重构必要性。

### A. 已确认的问题

---

#### D-01 关卡 UI 图标表与皮影生成表指向不同配置资产（功能错位）

1. **问题名称**：`CastIconList.config` 与 `CastSpawner.config` 在 Level_2/Level_3 指向不同 SO，导致索引错位与越界
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Presentation/UI/CastIconList.cs:50-54`（以 `config.casts` 下标命名图标）、`:58-63`（`hideOnClick=true`）
   - `Assets/Scripts/Presentation/UI/CastIconButton.cs:25,31`（解析名字为索引并发布）
   - `Assets/Scripts/Presentation/UI/CastSpawner.cs:36-42`（以 `config.casts[index]` 取 prefab）
   - 场景序列化：`Assets/Scenes/Level_2.unity` `[Content].config` = `CastSpawn_SO_L1.asset`、`[CastSpawner].config` = `CastSpawn_SO_L2.asset`；`Assets/Scenes/Level_3.unity` `[Content].config` = `CastSpawn_SO_L1.asset`、`[CastSpawner].config` = `CastSpawn_SO_L3.asset`
   - 资产实测条目：`L1` 2 条（`Plank_Color`, `Stone_Color`）、`L2` 3 条（`L2_Plank`, `L2_Rack`, `L2_Vat`）、`L3` 1 条（`L3_Plank`）
3. **当前实现方式**：两套组件各自持有 `CastSpawn_SO` 引用，靠"下标一致"这一隐式约定协作；Level_2/3 未保持引用一致。
4. **违反或涉及的设计原则**：SRP（配置所有权未收口）、可维护性（隐式跨组件契约无校验）、Unity 序列化数据一致性。
5. **为什么这是问题**：图标列表用 `CastSpawn_SO_L1` 生成下标 0/1，点击后 `CastSpawner` 却用 `CastSpawn_SO_L2`/`L3` 的下标解释。Level_2 点击图标 0 生成 `L2_Plank`（图标却是 `Plank_Color`）、点击图标 1 生成 `L2_Rack`（图标是 `Stone_Color`），第 3 项 `L2_Vat` 永远无法被点到；Level_3 点击图标 0 生成 `L3_Plank`（图标是 `Plank_Color`），点击图标 1 触发 `CastSpawner.cs:38` 的 `图标索引越界 1` 错误。
6. **可能造成的实际影响**：第 2、3 关出现"图标与生成物不符"、部分皮影无法放置、运行时报错；静态编译门与注释门完全无法发现。
7. **建议改进方向**：先在 Unity 编辑器把 Level_2/3 的 `CastIconList.config` 改为与同关 `CastSpawner.config` 一致（纯场景数据修复，零代码改动）；中期让 `CastIconList` 与 `CastSpawner` 共享同一个配置来源（例如同一组件持有两者，或由 `CastSpawner` 直接提供 `Spawn(int)` 方法替代全局索引事件），使下标契约在类型层面成立。
8. **严重程度**：**高**
9. **重构必要性**：**必须处理**

---

#### D-02 全局输入开关多方写入且无单一所有者

1. **问题名称**：`InputEnabledChanged` 由对话与玩家碰撞两处发布，无优先级/所有权，`DialogueUI.Finish()` 无条件恢复输入
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Logic/EventCenter.cs:35-40`
   - `Assets/Scripts/Presentation/Input/InputProvider.cs:19,24,28-33`（订阅并覆写 `_enabled`）
   - `Assets/Scripts/Presentation/UI/DialogueUI.cs:57`（禁用）、`:130`（无条件恢复 true）
   - `Assets/Scripts/Presentation/playerMove.cs:48-56`（碰门后禁用 false，无任何恢复调用）
3. **当前实现方式**：布尔信号由 `DialogueUI` 与 `playerMove` 共享写入，`InputProvider` 只接受最后一次写入值；`InputProvider.Tick()`（45-50）在 `_enabled=false` 时仍把 `submitPressed` 放进 `_render` 快照，以便对话能继续推进。
4. **违反或涉及的设计原则**：SRP、封装（全局可变状态无所有者）、DIP（通过静态事件隐式共享状态）。
5. **为什么这是问题**：`playerMove.TryEnterDoor()` 发出的 `false` 没有对应的恢复者，依赖下一场景 `DialogueUI.Finish()` 发出 `true` 来"碰巧"恢复；若某场景没有 `DialogueUI` 或对话提前中止路径改变，输入会永久锁死。反之，若对话与转场重叠，`DialogueUI.Finish()` 的 `true` 会覆盖转场期应有的禁用状态。`_enabled=false` 时仍透传 `submitPressed` 是隐式约定，仅由 `DialogueUI` 受益（当前无第二个 `SubmitPressed` 消费者，但无约束）。
6. **可能造成的实际影响**：换关后输入卡死、转场黑幕期间仍可操作、后续新增任何使用 `SubmitPressed` 的 UI 在禁用输入时意外响应。
7. **建议改进方向**：为输入启用状态设单一所有者（如 `InputProvider` 或 `GameRoot` 的显式状态机），用带原因/优先级的禁用令牌（或 `Push/Pop` 计数）替代裸 bool；区分" gameplay 输入禁用"与" UI 提交仍可用"两个通道，并把约定写进 `InputSnapshot` 的字段注释。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-03 静态事件总线语义混杂且含两组死事件

1. **问题名称**：`EventCenter` 中 `ChangeCamera` 同时表达事实与命令，`GetKey`/`TouchDoor` 无人使用
2. **涉及脚本及具体代码位置**：`Assets/Scripts/Logic/EventCenter.cs:7-47`；`CameraController.cs:87,122`；`CreatShadow.cs:46,55-67`；`SpawnMenuControl.cs:21,42-47`；`CastIconList.cs:79,89-92`
3. **当前实现方式**：6 组 `static event Action<...>` + `CallXxx` 发布方法；`ChangeCamera(bool isScreen)` 由相机飞行结束发布，被 `CreatShadow` 当作"生成影子+出生公鸡/清理"的命令，被 `SpawnMenuControl` 当作"显隐菜单"的信号；`GetKey`/`CallGetKey`、`TouchDoor`/`CallTouchDoor` 无任何发布与订阅。
4. **违反或涉及的设计原则**：ISP（订阅者被迫依赖 `bool isScreen` 这一与影子/菜单无关的相机细节）、SRP（单一事件承载多种语义）、可维护性。
5. **为什么这是问题**：把"相机切换完成"这一事实直接当作"生成游戏对象"的命令，使 `CreatShadow` 与 `SpawnMenuControl` 的触发时机硬绑定在相机协程结尾；共享 `isScreen` 布尔语义需要多处保持一致（注释中反复强调 `true` = 幕前）。同时 `AGENTS.md` §10 已规划未来事件命名应为"请求 `Request+动词`"与"事实过去式"两类，当前命名不一致（注：§10 明确说明规范针对"将来引入 EventBus<T> 时"，故此处不是对现行硬规则的违规）。
6. **可能造成的实际影响**：修改相机切换流程（如加过渡动画、中止切换）会意外破坏影子/公鸡/菜单生成；死事件增加维护噪音，误导后续开发者认为存在按键/门事件机制。
7. **建议改进方向**：删除 `GetKey`/`TouchDoor`；将 `ChangeCamera` 明确为"视角切换完成"的事实事件（或按 §10 规范命名），由场景级组合根/各自的状态机决定响应，而不是在事件回调里直接创建玩家；`CastIconList` 删除空订阅（见 **D-09**）。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-04 生成的 InputActions 与手写输入采样双轨并存且完全脱节

1. **问题名称**：`InputSys.cs`/`InputSys.inputactions` 全工程零引用，实际按键映射硬编码在 `InputProvider`
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Generated/InputSys.cs:77-1860`（自动生成 1860 行，Player 9 个 action、UI 10 个 action）
   - `Assets/Scripts/Presentation/Input/InputProvider.cs:35-76`（直接读 `Keyboard.current`/`Mouse.current`，硬编码 `a/d/w/s`、箭头键、`e/q/r/t`、`tab`、空格、鼠标左键）
   - `ProjectSettings/EditorBuildSettings.asset` 的 `m_configObjects` 登记了 `com.unity.input.settings.actions`
3. **当前实现方式**：两套输入定义并存，只有底层直接轮询路径生效；生成程序集 `Unfinished.Generated` 与 `Unity.InputSystem` 依赖仍被编译进 Presentation。
4. **违反或涉及的设计原则**：YAGNI / 可维护性（死代码与非单一事实来源），不违反分层原则。
5. **为什么这是问题**：`InputSys.inputactions` 中定义了 `Look`/`Attack`/`Interact`/`Crouch`/`Sprint` 等 19 个 action，而实际代码使用的按键集合与之只有部分重叠（如 `q`/`e`/`r`/`t` 在 `.inputactions` 中并未定义）；改键位必须改 C# 代码而非 Input Actions 资产，且两套定义会持续分歧。
6. **可能造成的实际影响**：输入相关改动容易改错地方；生成的 1860 行代码与程序集依赖带来无收益的编译与认知成本；无法利用 Input System 的 ControlScheme/重绑定能力。
7. **建议改进方向**：做出单一选择——① 启用 `InputSys` 生成类，由 `InputProvider` 消费 action 状态并保留 `RenderSnapshot`/`Snapshot` 双快照契约；或 ② 删除 `.inputactions` 与 `Generated` 程序集，仅保留直接轮询并把键位抽成可配置映射。注意 `AGENTS.md` §3 禁止手改 `Generated/`，操作需在 Unity 编辑器完成。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-05 `CreatShadow` 职责混杂（影子投影 + 公鸡出生 + 编辑器 Gizmo）

1. **问题名称**：`CreatShadow` 单类 411 行承担多个独立玩法与编辑期职责
2. **涉及脚本及具体代码位置**：`Assets/Scripts/Presentation/CreatShadow.cs:10-37`（三组字段）、`:44-67`（事件与分支）、`:69-86`（SpawnPlayer/ClearPlayer）、`:88-180`（Generate/Create2DItem/Clear）、`:195-313`（`#if UNITY_EDITOR` Gizmo）、`:315-408`（投影与缩放算法）
3. **当前实现方式**：`OnChangeCamera(true)` 依次调用 `Generate()` 与 `SpawnPlayer()`（`55-61`），`false` 时依次 `Clear()` 与 `ClearPlayer()`（`63-66`）；影子字典 `shadows` 与玩家引用 `spawnedPlayer` 并存于同一类。
4. **违反或涉及的设计原则**：SRP、内聚性。
5. **为什么这是问题**："幕前影子生成"与"玩家出生"是两个独立系统，仅共享同一触发时机；命名 `CreatShadow` 无法反映后者，导致找"公鸡在哪生成"的人不会先看 `CreatShadow`。同时纯几何投影算法（`ProjectToCurtain`、`GetBoundsCorners`、`ApplySpriteScale`、`GetShadowAlpha`）与 MonoBehaviour 生命周期混在一起，难以单独复用或验证。
6. **可能造成的实际影响**：改影子透明度/碰撞可能波及玩家出生；改出生点需打开 411 行大类；`OnDisable` 只调 `Clear()` 不调 `ClearPlayer()` 的非对称清理（见 **R-04**）正是职责混杂的直接后果。
7. **建议改进方向**：将"公鸡出生/销毁"拆成独立组件（如 `PlayerSpawner`），与 `CreatShadow` 同级订阅视角切换事实或由场景组合根显式编排；把纯投影/缩放/透明度计算抽成无场景依赖的纯函数类（可放 `Logic`，只接受 `Vector3`/`Bounds` 等值类型）；将编辑器 Gizmo 移入 `#if UNITY_EDITOR` 的独立 Drawer/组件。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-06 `CreatShadow` 投影失败哨兵值与临时旋转改写缺乏异常保护

1. **问题名称**：以 `Vector3.zero` 表示射线未命中；临时改写 `Renderer` 所在物体旋转后无 `try/finally` 恢复
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Presentation/CreatShadow.cs:315-324`（`ProjectToCurtain` 未命中返回 `Vector3.zero`）
   - `CreatShadow.cs:108-118`（`if (shadowPos != Vector3.zero)`；先保存 `rot`，设 `r.gameObject.transform.rotation = initialRot`，调用 `Create2DItem`，再恢复 `rot`）
   - `CreatShadow.cs:125-131`（`IsNameMatch` 用 `goName.Contains(pair.name)` 子串匹配）
3. **当前实现方式**：以世界原点作为"投影失败"哨兵；在 `Create2DItem` 期间临时改写源物体旋转以计算 3D 包围盒投影，之后恢复。
4. **违反或涉及的设计原则**：接口契约（哨兵值与合法值域重叠）、健壮性（异常安全）、封装。
5. **为什么这是问题**：若幕布平面上的合法命中点恰为 `(0,0,0)`，该影子会被静默跳过；若 `Create2DItem` 中任何一步抛异常（例如 `ApplySpriteScale` 除零、`shadows.Add` 重复键或 `tag` 异常），源物体的 `rotation` 将永久停留在 `initialRot`，场景摆位被破坏。`Contains` 子串匹配在 `pair.name` 较短（如 `"1"`）时会误匹配 `"10"`、`"01_Rock"` 等物体。
6. **可能造成的实际影响**：特定摆位下影子丢失；异常后场景 3D 纸片姿态错乱且难以回滚；名称相近的纸片产生错误影子。
7. **建议改进方向**：改为 `bool TryProjectToCurtain(..., out Vector3 hitPoint)`；用 `try/finally` 包裹旋转临时改写（更佳：把包围盒 8 角点在"逻辑初始旋转"下直接做数学变换，不修改场景 Transform）；名称匹配改为明确的前缀/精确规则并在 SO 注释中写明约定。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-07 `playerMove` 硬编码与状态管理分散，且 `CheckOutOfScreen` 存在空引用路径

1. **问题名称**：标签/动画参数/相机名/阈值散落硬编码；6 个状态位分散重置；缺组件时出屏分支解引用 `rb`
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Presentation/playerMove.cs:38,44`（`"Door"`）、`:76`（`"Ground"`）、`:54,86,87,114,127,134,191,192`（`"move"`/`"jump"`）、`:66`（`"screenCamera"`）、`:108`（`0.15f`）、`:182`（`-8f`）
   - 状态位：`movingR`/`movingL`（20-21）、`isjumping`/`jumpNow`（23-24）、`faceR`（26）、`isGrounded`（27）；重置分散在 `Start()`（90）、`CheckGrounded()`（111-115）、`CheckOutOfScreen()`（188-193）
   - 空引用路径：`CheckOutOfScreen()`（174-195）在 `:186` 直接 `rb.linearVelocity = Vector2.zero;`，而同文件 `CheckGrounded()`（104）与 `HandleVelocity()`（158）均有 `if (rb == null) return;`；`Start()`（81）在 `rb == null` 时仅 `Debug.LogError` 不停止
3. **当前实现方式**：所有玩法数值与状态直接写在 MonoBehaviour 内；`Start` 通过 `FindObjectsByType<Camera>` + 名字匹配找幕前相机；`FixedTick` 串联 5 个私有方法。
4. **违反或涉及的设计原则**：SRP（移动 + 换关 + 相机查找）、封装（public 字段 `isGrounded` 无外部读取）、内聚（状态分散）、DIP（直接依赖具体 Unity 组件与全局单例）。
5. **为什么这是问题**：`TagManager.asset` 中确有 `Door`/`Ground`/`icon` 三个 Tag，当前字符串是有效的，但重命名 Tag 或 Animator 参数时编译门不会报任何错，只会静默失效；`CheckOutOfScreen` 的空引用路径在 `Rigidbody2D` 缺失且玩家出屏时必然抛 `NullReferenceException`；按名字 `"screenCamera"` 找相机依赖场景对象命名，与 `CameraController.screenCam` 字段存在两套事实来源。
6. **可能造成的实际影响**：改 Tag/动画/相机名后玩法静默坏掉；缺组件时固定步持续抛异常；出屏恢复在相机名不符时被禁用（176 行直接 return）。
7. **建议改进方向**：把 Tag/动画参数/阈值改为 `[SerializeField]` 字段或常量集中定义，并把相机引用改为 Inspector 注入（与 `CameraController.screenCam` 共用事实来源）；将 `rb` 缺失视为 `Awake`/`Start` 的致命前置条件（禁用组件或显式报错返回）并统一空值守卫；用小型状态类/枚举收敛 `movingR`/`movingL`/`isjumping`/`jumpNow`；按 `AGENTS.md` §2 的意图，把纯速度/跳跃计算逐步下沉到 `Logic`，`playerMove` 退化为 `Rigidbody2D`/`Animator` 适配层。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-08 `DialogueUI` 反射探测文本组件且 `Attach()` 先改全局输入状态后判空

1. **问题名称**：运行时反射猜测可写 `string text` 属性；无对话时也触发输入禁用/恢复脉冲
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Presentation/UI/DialogueUI.cs:141-156`（`GetComponentsInChildren<Component>(true)` + `GetProperty("text")`）
   - `DialogueUI.cs:44-66`（`Attach()` 顺序：`:45` 显示根节点 → `:47-55` 找文本组件 → **`:57` 调 `CallInputEnabledChanged(false)`** → `:59-64` 才检查 `dialogue == null || sentences == null || 无有效句` → `Finish()`）
   - 场景事实：`Level_2.unity` 的 `DialogueUI.dialogue = {fileID: 0}`（null）
3. **当前实现方式**：为兼容 TMP 与 UGUI Text 使用反射按属性名探测；`Attach` 中先禁用输入再判定是否真的有对话可播。
4. **违反或涉及的设计原则**：封装与类型安全（反射替代编译期契约）、状态变更顺序（无副作用前置检查）。
5. **为什么这是问题**：`GetComponentsInChildren<Component>` 遍历顺序不确定，若 `textComponent` 子树中存在其他带可写 `string text` 的组件（如 `TMP_InputField`、`InputField` 或自定义组件），可能选中错误目标；对空对话场景（Level_2），`Attach()` 仍会发 `false` 再在 `Finish()` 发 `true`，产生无意义全局输入脉冲。
6. **可能造成的实际影响**：文本写到错误组件导致对话不可见；空对话场景下与输入开关有关的其他订阅者收到抖动信号。
7. **建议改进方向**：优先用接口适配器或 `[SerializeField]` 明确绑定 `TMP_Text`/`Text` 之一（若必须兼容两者，限定候选类型而非遍历全部 Component）；在 `CallInputEnabledChanged(false)` 之前完成"是否有对话"的判定。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-09 `CastIconList` 空订阅与 `hideOnClick` 行为互相矛盾

1. **问题名称**：`OnSpawned` 是空方法但保留订阅与"默认可重复放置"的注释；实际 `Rebuild()` 把每个图标设为点击即隐藏
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Presentation/UI/CastIconList.cs:58-63`（`btn.hideOnClick = true`）
   - `CastIconList.cs:77-92`（订阅 `SpawnCastByIndex`，`OnSpawned(int index)` 方法体只有注释，且注释写"此处默认不销毁（可重复放置）"）
   - `Assets/Scripts/Presentation/UI/CastIconButton.cs:17`（`hideOnClick = false` 默认）、`:33-34`（`if (hideOnClick) gameObject.SetActive(false);`）
3. **当前实现方式**：点击消耗行为由 `CastIconButton.hideOnClick` 实现；`CastIconList` 的订阅完全空转。
4. **违反或涉及的设计原则**：可维护性（死代码 + 误导性注释）、单一事实来源（消耗逻辑分散在两处）。
5. **为什么这是问题**：代码实际行为（一次性消费图标）与 `CastIconList.cs:87-91` 注释描述（默认不销毁、可重复放置）相反；空订阅每帧无成本但增加事件发布者与订阅关系的理解负担。
6. **可能造成的实际影响**：后续维护者按注释以为可以重复点击，或把消耗逻辑加到 `OnSpawned` 导致图标被销毁两次；静态分析/事件图出现误导性连线。
7. **建议改进方向**：明确产品意图（GGJ 原行为是一次性消耗图标）：删除空订阅 `OnSpawned` 与 `OnEnable`/`OnDisable`，并修正注释；若希望可重复放置，则把 `hideOnClick = true` 改为 `false` 并删除 `hideOnClick` 分支。
8. **严重程度**：**低**
9. **重构必要性**：**建议处理**

---

#### D-10 `Movable` 全 public 可变字段被三个类直接读写

1. **问题名称**：`Movable` 无封装约束，`InitPos` 与 6 个边界由 `CastSpawner` 从外部覆写
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Presentation/Movable.cs:10-20`（public 字段）、`:26`（`public Vector3 InitPos { get; set; }`）、`:28-33`（`Awake` 记录初始位置）
   - `Assets/Scripts/Presentation/UI/CastSpawner.cs:49-69`（`Instantiate` 后写 `localScale`/`localPosition`，再写 `Movable` 7 个字段，`:68` 注释说明 `Awake` 时记录的位置已过时）
   - `Assets/Scripts/Presentation/MoveController.cs:36,46-47,59,64-73`（读 `MOVABLE`/`InitPos`/边界，调 `Highlight`/`ClearHighlight`）
3. **当前实现方式**：把 `Movable` 当作纯数据袋（public 字段）+ 高亮表现组件；生成方先实例化再逐字段回填，并覆写 `InitPos` 修正 `Awake` 时序问题。
4. **违反或涉及的设计原则**：封装、SRP（数据持有 + 高亮 + 位置锚点）、内聚。
5. **为什么这是问题**：边界字段无负值/对称性校验（如 `maxUp < 0` 会让 `MoveController.HandleMove` 行为异常）；`InitPos` 的"生成后必须覆写"是一个隐藏时序契约，靠注释（`:67`）而非类型/方法保证；三处共同修改同一对象状态，问题定位需要同时看三个文件。
6. **可能造成的实际影响**：新增放置方式时漏写 `InitPos` 导致移动边界错位；配置负边界时无提示；`Movable` 命名暗示自己会移动，增加理解成本。
7. **建议改进方向**：在 `Movable` 上提供 `Configure(...)` 方法集中设置边界/开关/基准位置并做参数校验，将字段改为 `[SerializeField] private` + 只读属性；或在 `CastSpawner` 中先用正确变换创建实例、再让 `Movable.Awake` 捕获最终位置，消除 `InitPos` 覆写。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-11 `CameraController` 协程自读 `Time.deltaTime` 与 `GameRoot` 注入时间源混用

1. **问题名称**：渲染帧逻辑一部分由 `RenderTick(deltaTime)` 驱动，一部分由 `StartCoroutine` + `Time.deltaTime` 驱动
2. **涉及脚本及具体代码位置**：
   - `Assets/Scripts/Presentation/CameraController.cs:41-50`（`RenderTick` 接收 `GameRoot` 传入的 `unscaledDeltaTime`）
   - `CameraController.cs:52-88`、`90-123`（`FlyIntoScreen`/`FlyBack` 协程在 `:64`、`:106` 使用 `Time.deltaTime`，`:65,107` 用 `flyCurve.Evaluate(t / flyTime)`）
   - `GameRoot.cs:74-79`（`RenderTick` 用 `Time.unscaledDeltaTime`）
3. **当前实现方式**：Tab 触发在 `RenderTick`，实际相机插值在协程内自行推进；`isSwitching`（29）作为唯一互斥标志，无 `OnDisable` 重置或 `StopCoroutine`。
4. **违反或涉及的设计原则**：一致性（时间源与驱动模型）、可维护性（两套帧推进机制）。
5. **为什么这是问题**：`GameRoot` 刻意用 `unscaledDeltaTime` 保证转场/对话不受 `timeScale` 影响，但相机飞行读 `Time.deltaTime`，一旦游戏暂停（`timeScale=0`）相机飞行会卡住而对话/转场继续；`isSwitching` 若因组件禁用中断协程且未重置，状态会永久卡在切换中（需运行确认具体触发路径）。
6. **可能造成的实际影响**：暂停时相机切换与其余系统不一致；切换中断后 Tab 失效；时间步长来源不统一使帧序推理变复杂。
7. **建议改进方向**：把飞行插值状态机并入 `RenderTick(float deltaTime, ...)`，统一消费注入的 `deltaTime`，去掉协程与 `isSwitching` 手工标志（或至少改用 `Time.unscaledDeltaTime` 并在 `OnDisable` 重置状态/停协程）。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-12 `AGENTS.md` 与 `Docs/工程/工程速查.md` 多处描述与代码现状漂移

1. **问题名称**：宪章/速查中的脚本数量、驱动模型、类清单、事件机制描述与当前代码不符
2. **涉及脚本及具体代码位置**（文档位置）：
   - `AGENTS.md:36`："5 个程序集、9 个 `.cs`"（实测 6 个 asmdef、24 个 `.cs`，其中手写 23）
   - `AGENTS.md:168-170`："当前全工程只有 `GameRoot` 有 `Update()`；`FixedUpdate()` 已删除，固定步由 `Update()` 内的累加器驱动 `RunStep()`，`Physics.Simulate` 只在那里调一次"——实际 `GameRoot.cs:82-100` 存在 `FixedUpdate()`，且无 `RunStep()`/`Physics.Simulate`
   - `AGENTS.md:12`："5 个 asmdef"——实际 6 个（多 `Unfinished.Editor`）；`:14` 提到 `Unfinished.EditorTools` 但实际名为 `Unfinished.Editor`
   - `AGENTS.md:53,144-157,99-100` 提及 `CharacterConfig`/`PlayerConfig`/`EnemyConfig`/`LogicContext.GameTime`/`IStateMove`/`IMoveMotor`/`IHurtView`——这些类型在当前代码库中**均不存在**
   - `AGENTS.md:178`："UI 尚未接入：当前没有 `UIMgr`"——实际已有 6 个 UI 脚本与场景 Canvas
   - `AGENTS.md:231`："9 个手写文件、1,679 注释字符"——`Tools/comment-budget.json` 仅登记 9 个文件，而当前手写文件 23 个；`compile-gate.json` 仍封印于 `d4e2dfb`
   - `AGENTS.md:293`："本工程目前还没有 `EventBus`"——实际存在 `Logic/EventCenter.cs` 静态事件总线
   - `Docs/工程/工程速查.md:47`："挂在 6 个 `prefabs/paper/*.prefab`"——实测 29 个 paper 预制体挂 `Movable`
3. **当前实现方式**：宪章与速查停留在 2026-12-17 首次改造基线（`d4e2dfb`），后续 2026-12-18~22 的功能提交（`feat: 添加UI及素材`、`feat: 进场景对话` 等）未同步文档与门禁基线。
4. **违反或涉及的设计原则**：可维护性（文档作为"唯一把关人"失准）；`AGENTS.md` §11 自身要求"贴进去的路径必须真实存在，过期项就地改掉"。
5. **为什么这是问题**：`AGENTS.md` 明确是所有 AI Agent 的最高行为宪章，且项目无测试、无 review，文档是判断合规性的主要依据；按过期宪章执行会产生错误判断（例如试图删除 `GameRoot.FixedUpdate`、寻找不存在的 `CharacterConfig`、按旧注释预算封印门禁）。
6. **可能造成的实际影响**：后续维护者/Agent 依据错误规则改坏驱动模型；门禁基线与实际文件集合脱节，注释预算与警告基线失去约束力。
7. **建议改进方向**：以当前代码为准逐条修订 `AGENTS.md` 与 `Docs/工程/工程速查.md`（包括：把"FixedUpdate 已删除"改为真实的双帧驱动、修正 asmdef 数量与名称、删除未落地类的描述、记录 `EventCenter` 现状），并在确认无误后由用户按门禁流程重新封印基线。此为**文档治理**，不属于本次代码改动范围。
8. **严重程度**：**高**
9. **重构必要性**：**必须处理**

---

#### D-13 `GameRoot.AttachPending` 装配失败的根仍留在每帧分发列表中

1. **问题名称**：`Attach()` 抛异常被吞掉后，失败的场景根继续参与 `RenderTick`/`FixedTick` 分发
2. **涉及脚本及具体代码位置**：`Assets/Scripts/Presentation/Root/GameRoot.cs:50-56`（`RegisterSceneRoot` 同时插入 `_sceneRoots` 和 `_pendingAttach`）、`:102-124`（`AttachPending` 的 `try/catch` 只 `Debug.LogException(ex)`，未从 `_sceneRoots` 移除失败根）
3. **当前实现方式**：注册即进入正式列表，装配延后到驱动帧；装配失败仅记录异常。
4. **违反或涉及的设计原则**：健壮性、错误隔离（只隔离了同批其他根，未隔离失败根自身后续帧）。
5. **为什么这是问题**：若某 `ISceneRoot.Attach()` 因依赖缺失失败，其 `RenderTick`/`FixedTick` 可能每帧继续被调用并反复抛异常或未初始化状态下运行，刷屏且掩盖真正错误；`AGENTS.md` §5 要求"单个根抛异常不许拖垮其余根"，这一点已满足，但失败根本身未被剔除。
6. **可能造成的实际影响**：异常日志风暴、未装配组件产生连锁空引用、问题定位困难。
7. **建议改进方向**：`catch` 中同时 `UnregisterSceneRoot(batch[i])`（或标记失败态跳过后续分发），并保留一次性错误日志。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

#### D-14 `TagSelectorDrawer` 缺失命名空间，违反目录/命名空间对齐约定

1. **问题名称**：`Unfinished.Editor` 程序集下唯一脚本处于全局命名空间
2. **涉及脚本及具体代码位置**：`Assets/Scripts/Editor/TagSelectorDrawer.cs:1-24`（无 `namespace` 声明，类 `TagSelectorDrawer` 为全局类型）；对照 `Unfinished.Editor.asmdef` 的 `rootNamespace: "Unfinished.Editor"` 与 `AGENTS.md:59` "物理目录与命名空间严格对齐"
3. **当前实现方式**：全局命名空间中定义 `TagSelectorDrawer`。
4. **违反或涉及的设计原则**：模块化（命名边界）、项目既定约定（`AGENTS.md` §2）。
5. **为什么这是问题**：与项目其余 23 个脚本全部位于 `Unfinished.*` 命名空间不一致，可能与第三方/Unity 示例中的同名类冲突；`compile-gate.ps1` 不检查命名空间，故门禁未拦住。
6. **可能造成的实际影响**：低，主要是命名污染与约定不一致。
7. **建议改进方向**：把 `TagSelectorDrawer` 包进 `namespace Unfinished.Editor`（不影响 `[CustomPropertyDrawer]` 生效，也不影响 `Unfinished.Data.TagSelectorAttribute` 引用）。
8. **严重程度**：**低**
9. **重构必要性**：**建议处理**

---

#### D-15 三关场景重复装配 7 个组件且已产生字段漂移

1. **问题名称**：`Level_1/2/3.unity` 手工复制相同组件组合，配置出现多处不一致
2. **涉及脚本及具体代码位置**：
   - 三场景均挂 `CameraController`、`CreatShadow`、`MoveController`、`CastIconList`、`CastSpawner`、`DialogueUI`、`SpawnMenuControl`（GUID 核查结果见 `Dependency_Analysis.md` §7）
   - 已确认漂移：Level_2/3 的 `CastIconList.config`（**D-01**）、Level_2 的 `DialogueUI.dialogue = null`、Level_3 复用 `Dialogue_SO_1`（尽管存在 `Dialogue_SO_3.asset`）、三场景 `CreatShadow.enableShadowAlpha = 0`（透明度功能虽实现但当前全关关闭）
3. **当前实现方式**：每关在场景中独立摆放并手工配置 7 个组件及大量 Inspector 引用。
4. **违反或涉及的设计原则**：可维护性（重复配置无单一来源）、OCP（新增关卡需复制并逐项核对）。
5. **为什么这是问题**：重复手工装配正是 D-01 的直接成因；`Dialogue_SO_2`/`Dialogue_SO_3` 与 `MaterialSprite_SO`/`CastSpawn_SO` 的按关配套关系完全依赖人工记忆。
6. **可能造成的实际影响**：新增第 4 关或调整某一关配置时易漏改/错改，且编译门无法校验场景引用一致性。
7. **建议改进方向**：遵循 `AGENTS.md` §3「场景归你，AI 不写装配脚本」，由用户在 Unity 编辑器中把 7 个公共组件整理为一个"舞台骨架"预制体并按关卡覆写 SO 引用；同时为关键配置一致性补只读校验工具（仅查询、不改场景）。
8. **严重程度**：**中**
9. **重构必要性**：**建议处理**

---

### B. 潜在风险

---

#### R-01 `CreatShadow.Generate()` 先于 `SpawnPlayer()`，公鸡实例可能未参与当次影子生成

1. **问题名称**：影子生成与公鸡出生顺序导致新生成物体的影子缺失
2. **涉及脚本及具体代码位置**：`CreatShadow.cs:55-61`（`OnChangeCamera(true)` 中先 `Generate()` 后 `SpawnPlayer()`）、`:98`（`Generate` 扫描当时场景中的 `Renderer`）、`:77`（`SpawnPlayer` 才 `Instantiate(playerPre, ...)`）
3. **当前实现方式**：`Generate()` 扫描全场 `Renderer` 生成影子并 `Clear()` 旧影子；随后 `SpawnPlayer()` 生成公鸡。
4. **违反或涉及的设计原则**：时序契约（隐含依赖"被投影物体必须先于 Generate 存在"）。
5. **为什么这是问题**：运行时生成的公鸡若需要影子，当次不会被扫描；且切回幕后时 `Clear()` + `ClearPlayer()` 又同时销毁，公鸡影子可能从未产生。
6. **可能造成的实际影响**：幕前公鸡无对应影子或影子平台异常，需结合场景 `MatSprite_SO` 是否配置了公鸡名称匹配项确认。
7. **建议改进方向**：明确设计意图——若公鸡不需要影子，将出生逻辑完全独立；若需要，则先 `SpawnPlayer()` 再 `Generate()`，或让 `SpawnPlayer` 单独为新实例生成影子。
8. **严重程度**：**中**
9. **重构必要性**：**需运行确认后决定**（暂时保留待验证）

---

#### R-02 `GameRoot.OnDisable` 后重新启用不会重建 `InputProvider`

1. **问题名称**：`_inputProvider` 只在 `Awake` 创建、`OnDisable` 置空，再次启用时输入永久失效
2. **涉及脚本及具体代码位置**：`GameRoot.cs:20-34`（`Awake` 创建）、`:41-47`（`OnDisable` 调 `Dispose()` 并置 null）、`:71-72,89-99`（`Update`/`FixedUpdate` 使用 `?.` 空条件运算符静默跳过）
3. **当前实现方式**：禁用/启用对称处理不完整。
4. **违反或涉及的设计原则**：Unity 生命周期对称性、健壮性。
5. **为什么这是问题**：Unity 组件 `enabled` 切换会触发 `OnDisable`/`OnEnable`，但代码中无 `OnEnable` 重建逻辑；`?.` 使失效静默发生，无报错。
6. **可能造成的实际影响**：编辑器中临时禁用再启用 `GameRoot` 后，输入无响应且无错误提示。
7. **建议改进方向**：在 `OnEnable` 中按惰性判空重建 `InputProvider` 并 `Init()`，或将 `InputProvider` 的创建/销毁与 `Awake`/`OnDestroy` 对齐。
8. **严重程度**：**低**
9. **重构必要性**：**暂时保留**

---

#### R-03 `Singleton<T>.Instance`  getter 隐式创建 `GameRoot` 与常驻转场层

1. **问题名称**：任意场景根 `OnEnable` 首次访问 `GameRoot.Instance` 会触发 `new GameObject` + `SceneTransition.CreatePersistent()`
2. **涉及脚本及具体代码位置**：`Singleton.cs:11-27`（`FindFirstObjectByType<T>()` 或 `new GameObject(typeof(T).Name)` + `AddComponent<T>()`）、`GameRoot.cs:20-34`（`Awake` 创建 `InputProvider` 与 `SceneTransition`）、`CameraController.cs:13`、`MoveController.cs:14`、`playerMove.cs:11`、`DialogueUI.cs:13`
3. **当前实现方式**：依赖 `Instance` 懒创建，无场景中预置的 GameRoot。
4. **违反或涉及的设计原则**：装配时序显式性（副作用隐藏在属性 getter 中）。
5. **为什么这是问题**：组件启用顺序会影响首次访问 `Instance` 的调用栈；`AddComponent<T>()` 在 getter 内触发 `Awake`，进而创建 `DontDestroyOnLoad` 的 `SceneTransition` + `TransitionMask`；这种隐式引导虽方便，但使启动时序难以推理。
6. **可能造成的实际影响**：正常玩法下可用；若在编辑器/测试中以非标准顺序启用组件，可能生成多个常驻对象或意外 Canvas。
7. **建议改进方向**：保留现有懒创建（对个人项目足够实用），但把"谁先触发 Instance"作为已知启动时序写进文档；若后续需要多场景测试，改为显式引导入口。
8. **严重程度**：**低**
9. **重构必要性**：**暂时保留**

---

#### R-04 `CreatShadow.OnDisable` 只清影子不清公鸡

1. **问题名称**：`OnDisable` 调用 `Clear()` 但未调用 `ClearPlayer()`，与 `OnChangeCamera(false)` 不对称
2. **涉及脚本及具体代码位置**：`CreatShadow.cs:49-53`（`OnDisable` → `Clear()`）、`:63-66`（`OnChangeCamera(false)` → `Clear()` + `ClearPlayer()`）、`:81-86`（`ClearPlayer`）
3. **当前实现方式**：视角切回幕后时会销毁公鸡，但组件被禁用时只销毁影子。
4. **违反或涉及的设计原则**：资源/对象生命周期一致性。
5. **为什么这是问题**：若组件在幕前视角期间被禁用（如场景卸载前的某个时机），会留下无影子的公鸡实例。
6. **可能造成的实际影响**：非常规路径下残留玩家 GameObject；场景切换时通常随场景销毁，故实际影响有限。
7. **建议改进方向**：`OnDisable` 中同时调用 `ClearPlayer()`（或在拆分 `PlayerSpawner` 后由各自组件对称管理）。
8. **严重程度**：**低**
9. **重构必要性**：**建议处理**

---

#### R-05 `SpawnMenuControl._inDialogue` 仅靠 `DialogueFinished` 事件清除

1. **问题名称**：初始状态由 `FindFirstObjectByType<DialogueUI>` 推断，清理由单一事件负责，存在状态不同步风险
2. **涉及脚本及具体代码位置**：`SpawnMenuControl.cs:34-40`（`Start` 中类型查找）、`:49-53`（仅 `OnDialogueFinished` 清 `_inDialogue`）、`:55-61`（`Apply`）
3. **当前实现方式**：三个布尔条件（`_inScreenView`、`_inDialogue`、`mainCamera.enabled`）相与决定菜单显隐。
4. **违反或涉及的设计原则**：状态管理分散（对话状态在 `DialogueUI` 与 `SpawnMenuControl` 各存一份）。
5. **为什么这是问题**：若 `DialogueUI` 被禁用/销毁而未触发 `Finish()`（不会发布 `DialogueFinished`），菜单会永久隐藏；`Start()` 与 `DialogueUI.Attach()` 的帧序依赖 `GameRoot` 的"下一帧 Attach"约定。
6. **可能造成的实际影响**：非常规启停顺序下生成菜单不显示。
7. **建议改进方向**：由 `DialogueUI` 暴露当前是否活跃的状态查询，或在对话组件 `OnDisable` 时同样发布结束事实，避免双份状态副本。
8. **严重程度**：**低**
9. **重构必要性**：**暂时保留**

---

#### R-06 静态 `EventCenter` 不随场景卸载自动清空订阅

1. **问题名称**：静态事件委托链持有订阅者引用，依赖各组件 `OnDisable` 正确退订
2. **涉及脚本及具体代码位置**：`EventCenter.cs:5-48`；订阅点 `InputProvider.cs:19,24`、`CreatShadow.cs:46,51`、`CastIconList.cs:79,84`、`CastSpawner.cs:21,26`、`SpawnMenuControl.cs:21-28`
3. **当前实现方式**：全部实际订阅已 `+=`/`-=` 成对，且 `GameRoot` 常驻不随场景销毁。
4. **违反或涉及的设计原则**：Unity 对象生命周期与静态引用。
5. **为什么这是问题**：一旦新增订阅遗漏 `OnDisable -=`，场景卸载后静态事件仍持有已销毁 MonoBehaviour 的委托，回调时会触发 "MissingReferenceException" 并阻止 GC。
6. **可能造成的实际影响**：当前配对正确故无实际故障；属于新增代码时的回归风险。
7. **建议改进方向**：保持"订阅必配对"代码审查纪律，或改用随场景生命周期创建/销毁的实例事件总线（由 `GameRoot` 持有）。
8. **严重程度**：**低**
9. **重构必要性**：**建议处理**（规范层面，非紧急）

---

#### R-07 `InputProvider._jump` 锁存无独立释放条件

1. **问题名称**：`_jump` 在 `Tick()` 中置 true，仅在 `BeginStep()`/`Clear()` 清零，跨帧缓冲语义未显式文档化
2. **涉及脚本及具体代码位置**：`InputProvider.cs:12,45-50,73,78-82,89-94`
3. **当前实现方式**：渲染帧空格按下时 `_jump = true`；`BeginStep()` 组装 `_step` 时带上 `_enabled && _jump` 并清零。
4. **违反或涉及的设计原则**：输入时序契约（缓冲窗口由 Unity 帧率与 FixedUpdate 频率隐式决定）。
5. **为什么这是问题**：若连续两个渲染帧内没有 `FixedUpdate`，`_jump` 会保留到下一物理步；这实际提供了跳跃输入缓冲，但属于隐式行为；`Clear()` 与 `_enabled=false` 分支能清零，其他路径无泄漏。
6. **可能造成的实际影响**：低；特定帧率下跳跃触发时机可能与预期略有差异。
7. **建议改进方向**：把"跳跃输入缓冲到最近一个物理步"作为显式契约写进代码注释或改为带超时的缓冲区。
8. **严重程度**：**低**
9. **重构必要性**：**暂时保留**

---

### C. 需要结合实际运行才能确认的问题

#### U-01 幕前公鸡是否真正拥有影子、影子平台碰撞是否可正常站立
1. **问题名称**：`Generate()` 与 `SpawnPlayer()` 顺序、以及 `enableShadowAlpha=0`、`MatSprite_SO` 中是否含公鸡名称匹配项，共同决定幕前实际影子表现
2. **涉及脚本及具体代码位置**：`CreatShadow.cs:55-61,77,98,125-131`；场景 `[CreatShadow]` 的 `enableShadowAlpha=0`、三关 `MaterialSprite_SO_L*.asset`
3. **当前实现方式**：静态可见的事实是"先生成影子后生成公鸡"、且三关关闭了距离透明度；无法从代码确定 `MatSprite_SO` 中是否配置了与 `"rooster"` 或实例名匹配的 `pair.name`，也无法确定影子 Collider 是否恰好位于公鸡落脚点。
4. **违反或涉及的设计原则**：见 **R-01**。
5. **为什么这是问题**：若影子缺失或不可站立，幕前 2D 玩法链路（`playerMove.CheckGrounded` 依赖 `Ground` 层）会中断；但静态证据只能定位嫌疑点。
6. **可能造成的实际影响**：公鸡掉落并反复重置到出生点，或幕前无影子可踩。
7. **建议改进方向**：在 Unity 中实际切到幕前视角，检查是否生成对应 `2D_` 影子、其 `BoxCollider2D` 是否启用且位于 `Ground` 层，再决定是否调整生成顺序（R-01）。
8. **严重程度**：**中（待验证）**
9. **重构必要性**：**需运行确认**

#### U-02 换关与对话期间的输入锁定时序
1. **问题名称**：碰门禁用输入 → 加载新场景 → `DialogueUI.Attach` 发 `false` → `Finish` 发 `true` 的时序是否存在输入卡死或短暂可操作窗口
2. **涉及脚本及具体代码位置**：`playerMove.cs:48-56`、`SceneTransition.cs:65-96`、`DialogueUI.cs:39-67,126-132`、`InputProvider.cs:28-33,45-50`
3. **当前实现方式**：静态可读出调用链，但 Unity 场景加载与 `OnEnable`/`Attach` 的实际帧序、以及 `TransitionMask` 淡入期间点击穿透情况需运行验证。
4. **违反或涉及的设计原则**：见 **D-02**。
5. **为什么这是问题**：`InputEnabledChanged` 多方写入的竞态只能在真实帧序下确认是否产生实际卡死。
6. **可能造成的实际影响**：换关后需重启游戏才能操作（最坏），或黑幕期间误触发。
7. **建议改进方向**：实机连续通过 Level_1 → Level_2 → Level_3 的门，观察转场后输入与生成菜单状态；依据实测结果落实 D-02 的单一所有者改造。
8. **严重程度**：**中（待验证）**
9. **重构必要性**：**需运行确认**

#### U-03 `timeScale` 与相机飞行 / 转场 / 对话的时间源一致性
1. **问题名称**：`CameraController` 用 `Time.deltaTime`，其余驱动与转场用 `unscaledDeltaTime`，暂停时表现是否异常
2. **涉及脚本及具体代码位置**：`CameraController.cs:64,106`、`GameRoot.cs:74,93`、`SceneTransition.cs:65-96`、`TransitionMask.cs:72`
3. **当前实现方式**：代码中未见修改 `Time.timeScale` 的位置，但项目可能在后续或外部系统中使用。
4. **违反或涉及的设计原则**：见 **D-11**。
5. **为什么这是问题**：当前无 timeScale 操作故大概率无现网故障；属于未来引入暂停功能时的隐患。
6. **可能造成的实际影响**：暂停时 Tab 切视角卡在半途。
7. **建议改进方向**：按 D-11 统一时间源。
8. **严重程度**：**低（待验证）**
9. **重构必要性**：**需运行确认 / 暂时保留**

#### U-04 编辑器 Gizmo 的每帧全场扫描性能
1. **问题名称**：`CreatShadow.OnDrawGizmos()` 每次编辑器重绘都执行 `FindObjectsByType<Renderer>` 与 `Physics.Raycast`
2. **涉及脚本及具体代码位置**：`CreatShadow.cs:271-312`（`:280` 全场查找，`:297` 射线检测）；另有 `playerMove.cs:199-228` 的 `Physics2D.Raycast` Gizmo
3. **当前实现方式**：`#if UNITY_EDITOR` 中的调试绘制，非运行时路径。
4. **违反或涉及的设计原则**：编辑器性能（非运行时热路径，不违反 `AGENTS.md` §6 的运行时 0 GC 条款）。
5. **为什么这是问题**：场景物体较多时可能拖慢编辑器 Scene 视图，但当前场景规模较小，实际影响未知。
6. **可能造成的实际影响**：编辑器卡顿（仅在打开 Scene 且启用 Gizmos 时）。
7. **建议改进方向**：若实测卡顿，限定扫描范围到 `parent` 子树或缓存候选列表。
8. **严重程度**：**低（待验证）**
9. **重构必要性**：**暂时保留**

---

### D. 纯粹风格偏好（不作为设计缺陷）

| 编号 | 现象 | 具体位置 | 为何不作为缺陷 |
| --- | --- | --- | --- |
| S-01 | 命名大小写与拼写：`playerMove`（小写开头）、`CreatShadow`（Creat）、`MOVABLE` 全大写字段、`BorderXY`/`BorderZ` 非 C# 命名风格、`updateColors`/`GetAllRenderers` 私有方法命名 | `playerMove.cs:7`、`CreatShadow.cs:8`、`Movable.cs:20,49,57`、`CastSpawn_SO.cs:43,46` | 不影响行为、依赖或可维护性判断，重命名会触及场景/预制体引用；属风格统一问题 |
| S-02 | 中文注释较多且含 GGJ 来源说明、历史背景句 | `CreatShadow.cs`、各 UI 脚本文档注释 | 受 `Docs/工程/注释规范.md` 与 `Tools/comment-lint.ps1` 预算约束；当前 `comment-budget.json` 封印于 9 个文件，未覆盖新增脚本，属**门禁治理**问题（见 D-12），而非代码设计缺陷 |
| S-03 | 同一文件内定义多个相关类型：`MatSprite_SO.cs` 含 `MaterialSpritePair`/`TagSelectorAttribute`，`CastSpawn_SO.cs` 含 `CastSpawnPair`，`ISceneRoot.cs` 含 `SceneOrder` 与 3 个接口 | 对应文件 | 与 Unity 序列化配套类型就近定义是常见且合理的组织方式，不构成违反 SRP 或模块化 |

---

## 8. 明确保留的合理设计（不要为了重构而重构）

1. **唯一驱动入口与双帧快照**：`GameRoot.Update`/`FixedUpdate` + `IRenderTicked`/`IPhysicsTicked` + `InputSnapshot` 的 `in` 传参（`GameRoot.cs:66-100`、`ISceneRoot.cs:30-39`），帧序清晰、0 GC，是项目最扎实的部分。
2. **接口隔离**：`ISceneRoot`/`IRenderTicked`/`IPhysicsTicked` 三个小接口按需实现，无胖接口。
3. **稳定顺序插入与幂等装配**：`InsertByOrder`（`GameRoot.cs:126-133`）、`AttachPending` 的 Unity 伪 null 判定与异常隔离（`:109-123`）、`DialogueUI.Attach` 的 `_attached` 守卫（`:39-42`），细节考虑周到。
4. **层级与门禁**：6 个 asmdef 单向依赖、无循环依赖、`compile-gate.json` 零放行零基线警告；`Tools/compile-gate.ps1` 现场按 asmdef 重扫编译并守卫越层/游离文件/私自 `Update`。
5. **SO 数据驱动**：3 个 ScriptableObject + 中文 Tooltip 承载配置，运行时只读消费；`SceneName.TryGetLevelId` 对 ASCII 数字的严格校验（`SceneName.cs:31-38`）避免 `int.TryParse` 的宽松陷阱。
6. **Unity 层与物理层一致性**：3D `Curtain` 层（索引 6，`m_Bits=64`）与 2D `Ground` 层（索引 9，`m_Bits=512`）在 `TagManager.asset`、`CreatShadow`、`rooster.prefab` 三处一致；`Movable` 使用 `MaterialPropertyBlock` 高亮（`Movable.cs:52-55`）避免污染共享材质。
7. **无场景依赖的常驻 UI 层**：`SceneTransition.CreatePersistent` 与 `TransitionMask.CreatePersistent` 运行时构建，不依赖场景摆放，转场使用 `unscaledDeltaTime`。
8. **Editor 绘制工具合规**：`TagSelectorDrawer` 是只读 PropertyDrawer，没有写场景/预制体的菜单工具，符合 `AGENTS.md` §3 禁令。

---

## 9. 覆盖与无法确认事项

- **脚本覆盖**：24/24（100%），包含 `Generated/InputSys.cs` 全文；未分析文件 **0**。
- **未运行的验证**：遵守"严禁修改现有代码与项目结构"的要求，本次**未执行** `pwsh Tools/compile-gate.ps1`（该脚本会向 `Temp/compile-gate/` 写入临时工程）与 `pwsh Tools/comment-lint.ps1`；当前编译状态以 `AGENTS.md`/`Docs/工程/工程速查.md` 记载的 2026-12-17 基线为参考，**未在本次实跑复核**。
- **静态分析无法确认的事项**：见 §7 C 组 U-01~U-04（影子实际生成与可站立性、换关输入时序、timeScale 行为、编辑器 Gizmo 性能）；此外，动画状态机 `.controller` 中的过渡条件、`Audio`/后期处理/渲染管线效果、以及场景中 3D 灯光与幕布的实际空间关系未纳入本次代码设计评估范围。
