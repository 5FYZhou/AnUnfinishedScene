# Refactoring_Plan — 分阶段重构建议与实施顺序

> **已封印（2026-12-23）**：本文为当日现状快照，内容不再修改。

> 依据：`Design_Review.md` 的问题证据（D-01~D-15、R-01~R-07、U-01~U-04）。
> 原则：**不为了套用设计模式而重构，不过度抽象，优先解决职责混乱、耦合过高、重复逻辑与状态管理不清晰**；保留 `Project_Overview.md` §8 / `Design_Review.md` §8 列出的合理设计。
> 本文件只给方案，不含任何代码或场景改动。所有涉及场景/预制体/资产的操作必须由用户在 Unity 编辑器中完成（`AGENTS.md` §3「场景归你，AI 不写装配脚本」）。

---

## 1. 优先级总览

| 阶段 | 主题 | 条目 | 性质 | 功能影响 | 风险 |
| --- | --- | --- | --- | --- | --- |
| **P0** | 数据与文档纠偏（零代码改动） | P0-1 ~ P0-3 | 场景数据 / 文档 | 修复已确认功能缺陷 | 极低 |
| **P1** | 全局状态与事件收口 | P1-1 ~ P1-4 | 小范围代码 | 保持现有行为，消除竞态 | 低~中 |
| **P2** | 职责拆分与封装收敛 | P2-1 ~ P2-4 | 中范围代码 | 保持现有行为 | 中 |
| **P3** | 输入与驱动统一（可选决策） | P3-1 ~ P3-3 | 结构性决策 | 可能改变手感/配置方式 | 中~高 |
| **P4** | 暂缓 / 明确不做 | 见 §6 | — | — | — |

推荐执行顺序：**P0 → 实机验证 U-01/U-02 → P1 → P2 →（按需要）P3**。每一阶段结束后跑一次 `pwsh Tools/compile-gate.ps1` 与 `pwsh Tools/comment-lint.ps1`，并在 Unity 中走一遍 Level_1 → Level_2 → Level_3 的主流程。

---

## 2. P0 — 数据与文档纠偏（先修已确认缺陷，零代码改动）

### P0-1 统一 Level_2 / Level_3 的图标表与生成表配置【最高优先级】

- **重构前现状**：`Level_2.unity` 中 `[Content] CastIconList.config = CastSpawn_SO_L1.asset`、`[CastSpawner] CastSpawner.config = CastSpawn_SO_L2.asset`；`Level_3.unity` 中 `CastIconList.config = CastSpawn_SO_L1.asset`、`CastSpawner.config = CastSpawn_SO_L3.asset`；三份 SO 条目数分别为 2 / 3 / 1（证据：`Design_Review.md` D-01）。
- **重构后目标结构**：每个关卡 `CastIconList.config` 与 `CastSpawner.config` 指向**同一个** `CastSpawn_SO_L*.asset`。
- **涉及脚本 / 资源**：不修改 `.cs`；用户在 Unity 编辑器修改 `Assets/Scenes/Level_2.unity`、`Assets/Scenes/Level_3.unity` 的 `Content` 节点 `CastIconList.config` 字段。
- **解决什么问题**：消除图标与生成物错位、Level_3 索引 1 越界报错、Level_2 第 3 项无法放置。
- **是否影响现有功能**：修复而非破坏；Level_1 行为不变，Level_2/3 从"错位"变为"按本关配置正确生成"。
- **重构风险**：极低（纯 Inspector 引用修改，需保存场景）。
- **对后续扩展的实际价值**：先止损，再谈结构优化；避免把错误配置带入后续重构验收。

### P0-2 补齐关卡对话配置与明确影子透明度开关

- **重构前现状**：`Level_2.unity` 的 `DialogueUI.dialogue = null`（虽会安全跳过，但会触发无意义输入开关脉冲，D-08）；`Level_3.unity` 复用 `Dialogue_SO_1.asset`，而 `Dialogue_SO_3.asset` 存在但未使用；三关 `CreatShadow.enableShadowAlpha = 0` 使已实现的距离透明度功能完全关闭。
- **重构后目标结构**：按关卡设计意图统一决定每关是否使用 `Dialogue_SO_n.asset`；确认是否需要开启 `enableShadowAlpha`（若不需要，可考虑后续清理该死功能，见 §6）。
- **涉及脚本 / 资源**：`Assets/Scenes/Level_2.unity`、`Level_3.unity`、`Assets/Resources/Data/Dialogue_SO_2.asset`、`Dialogue_SO_3.asset`。
- **解决什么问题**：消除配置漂移与未使用资产，明确功能开关意图。
- **是否影响现有功能**：若开启 `enableShadowAlpha`，影子透明度会随离幕布距离变化，属于观感变化，需用户确认后决定。
- **重构风险**：低。
- **对后续扩展的实际价值**：让"每关配置表"成为可信事实来源。

### P0-3 同步宪章与工程速查，按当前代码重封门禁基线

- **重构前现状**：`AGENTS.md:36` 仍写"9 个 `.cs`"、`:168-170` 称"FixedUpdate 已删除、由 Update 累加器驱动 RunStep"、`:53/144-157` 列出不存在的 `CharacterConfig`/`LogicContext`/`IStateMove`、`:293` 称"还没有 EventBus"；`Docs/工程/工程速查.md:47` 称"6 个 paper 预制体"；`Tools/comment-budget.json` 仅登记 9 个手写文件（当前 23 个）；`compile-gate.json` 封印于 `d4e2dfb`（D-12）。
- **重构后目标结构**：`AGENTS.md` 与 `Docs/工程/工程速查.md` 如实反映 6 个 asmdef / 24 个 `.cs` / `GameRoot` 双帧驱动 / `EventCenter` 现状 / 29 个 paper 预制体；在确认无新增警告与越层后，按门禁流程重新封印注释与编译基线。
- **涉及脚本 / 文档**：`AGENTS.md`、`Docs/工程/工程速查.md`、`Tools/comment-budget.json`、`Tools/compile-gate.json`（基线只能由 `-Mode seal` / `-Seal` 改写，禁手改）。
- **解决什么问题**：让唯一把关人（宪章 + 门禁）重新与代码一致，避免后续 Agent 依据过期条款改坏驱动模型。
- **是否影响现有功能**：不影响运行时。
- **重构风险**：低；注意注释预算"只降不升"与封印口径，需按 `AGENTS.md` §7 执行。
- **对后续扩展的实际价值**：**高**——后续所有重构的合规判据都依赖准确的宪章与基线。

---

## 3. P1 — 全局状态与事件收口（低风险、高收益）

### P1-1 为输入启用状态建立单一所有者，消除多方写

- **重构前现状**：`EventCenter.InputEnabledChanged` 由 `DialogueUI.cs:57,130` 与 `playerMove.cs:52` 三处发布，`InputProvider.cs:19,28-33` 单方接受最后一次 bool；`DialogueUI.Finish()` 无条件写 `true`；`_enabled=false` 时仍透传 `submitPressed` 供对话推进（D-02）。
- **重构后目标结构**：由 `InputProvider`（或 `GameRoot`）独占输入启用状态，提供带原因的禁用/恢复接口（例如 `Disable(reason)` / `Enable(reason)` 或引用计数 `PushDisable`/`PopDisable`）；把"玩法输入禁用"与"UI 提交仍生效"拆成两个显式通道，在 `InputSnapshot` 的字段注释中写明契约。
- **涉及脚本**：`Logic/EventCenter.cs`、`Presentation/Input/InputProvider.cs`、`Presentation/UI/DialogueUI.cs`、`Presentation/playerMove.cs`。
- **解决什么问题**：消除对话与换关叠加时的输入锁死/提前恢复风险，暴露隐式 `submitPressed` 约定。
- **是否影响现有功能**：若保持"对话禁用玩法输入但允许提交推进、碰门禁用输入直到新场景对话结束"的现有行为，则对玩家无感知变化；需实机验证 U-02。
- **重构风险**：中——输入时序是核心链路，改动后必须走完三关对话 + 换关 + Tab 切视角全链路。
- **对后续扩展的实际价值**：高——后续新增菜单/暂停/过场时可直接复用禁用令牌，不再互相踩踏。

### P1-2 明确 `ChangeCamera` 语义并清理死事件

- **重构前现状**：`EventCenter.cs` 6 组事件中 `GetKey`、`TouchDoor` 零使用；`ChangeCamera(bool)` 由 `CameraController` 发布，被 `CreatShadow` 当作生成/销毁影子与公鸡的命令、被 `SpawnMenuControl` 当作菜单显隐信号（D-03）。
- **重构后目标结构**：删除 `GetKey`/`TouchDoor`；保留 `ChangeCamera(bool)` 作为"视角切换完成"的事实事件（命名可逐步对齐 `AGENTS.md` §10 的事实过去式约定，但**不必**为此引入新的 `EventBus<T>` 泛型框架）；让 `CreatShadow` 与 `SpawnMenuControl` 继续订阅，但通过注释/方法名明确表示"响应事实"，而不是让相机协程承担生成编排。
- **涉及脚本**：`Logic/EventCenter.cs`、`Presentation/CameraController.cs`、`Presentation/CreatShadow.cs`、`Presentation/UI/SpawnMenuControl.cs`。
- **解决什么问题**：去掉死代码，降低相机视角变化与玩法生成之间的隐式绑定强度。
- **是否影响现有功能**：删除死事件无影响；若同时改名事件，需同步全仓 grep（含 `Docs/**/*.md` 引用，遵守 §10 第 7 条）。
- **重构风险**：低。
- **对后续扩展的实际价值**：中——为 P2-1 拆分 `CreatShadow` 铺路，但不提前引入新抽象。

### P1-3 修复 `DialogueUI` 的判空顺序与文本组件探测

- **重构前现状**：`DialogueUI.Attach()` 在 `:57` 先发 `InputEnabledChanged(false)`，`:59-64` 才检查是否真的有对话；`FindTextComponent()`（`:141-156`）反射遍历全部 `Component` 寻找可写 `string text` 属性（D-08）。
- **重构后目标结构**：把"定位文本组件 + 判定有有效句子"全部放在禁用输入之前；文本组件探测限定候选类型（如 `TMPro.TMP_Text` 与 `UnityEngine.UI.Text`）或提供明确的序列化引用/适配接口，避免遍历任意 Component。
- **涉及脚本**：`Presentation/UI/DialogueUI.cs`、`Logic/EventCenter.cs`（若 P1-1 改接口则同步）。
- **解决什么问题**：消除空对话场景的输入脉冲与反射误选风险。
- **是否影响现有功能**：保持 TMP/UGUI 兼容与逐字显示行为；需实机验证 Level_1/3 对话与 Level_2 无对话路径。
- **重构风险**：低。
- **对后续扩展的实际价值**：中——对话组件成为可预测的状态机，便于后续加跳过/存档。

### P1-4 清理空订阅与统一图标消耗行为

- **重构前现状**：`CastIconList.cs:77-92` 订阅 `SpawnCastByIndex` 但 `OnSpawned` 为空、注释称"默认可重复放置"，而 `Rebuild()`（`:58-63`）实际设 `hideOnClick = true` 使图标点击即隐藏（D-09）。
- **重构后目标结构**：若产品意图是"一次性消耗图标"：删除 `CastIconList` 的空订阅与 `OnEnable`/`OnDisable`，修正注释；若意图是"可重复放置"：把 `hideOnClick` 设为 `false` 并移除 `CastIconButton` 的隐藏分支。
- **涉及脚本**：`Presentation/UI/CastIconList.cs`、`Presentation/UI/CastIconButton.cs`。
- **解决什么问题**：消除死代码与注释/行为矛盾。
- **是否影响现有功能**：选择"一次性消耗"则完全保持现状；选择"可重复放置"会改变玩法，需用户确认。
- **重构风险**：极低。
- **对后续扩展的实际价值**：低~中，主要是降低事件图噪音。

---

## 4. P2 — 职责拆分与封装收敛（保持行为不变）

### P2-1 拆分 `CreatShadow` 的公鸡出生职责与纯投影算法

- **重构前现状**：`CreatShadow.cs` 411 行，同时负责影子生成（`Generate`/`Create2DItem`/`ApplySpriteScale`/`ApplyCollider`/`GetShadowAlpha`）、公鸡出生销毁（`SpawnPlayer`/`ClearPlayer`）、编辑器 Gizmo（195-313）；`OnDisable` 只 `Clear()` 未 `ClearPlayer()`（D-05、R-04）；`Generate()` 先于 `SpawnPlayer()`（R-01）；`ProjectToCurtain` 用 `Vector3.zero` 哨兵且临时改写源物体旋转无 `try/finally`（D-06）。
- **重构后目标结构**：
  - `CreatShadow` 只保留"影子映射与生成/清理"（含 `try/finally` 保护或纯数学变换、布尔返回的 `TryProjectToCurtain`）；
  - 新增同级组件 `PlayerSpawner`（或由场景组合根直接编排）负责 `playerPre`/`birthPoint`/`playerPosOffSet` 与 `SpawnPlayer`/`ClearPlayer`，订阅同一视角事实事件；
  - 纯几何计算（8 角点投影、包围盒缩放、透明度插值）抽为不依赖场景对象的纯函数类，可放入 `Logic`（遵守 `AGENTS.md` §2 "Logic 只许纯值类型"）；
  - `#if UNITY_EDITOR` Gizmo 保留在组件内或移至独立 Editor 绘制组件（只读，符合 §3）。
- **涉及脚本**：`Presentation/CreatShadow.cs`、（新）`Presentation/PlayerSpawner.cs`、（可选新）`Logic/ShadowProjection.cs`，以及 `Assets/Scenes/Level_1~3.unity`（组件拆分需用户在编辑器中迁移序列化字段）。
- **解决什么问题**：SRP、异常安全、哨兵值歧义、`OnDisable` 清理不对称、R-01 顺序问题可一并明确。
- **是否影响现有功能**：目标为行为等价；须实机确认 U-01（公鸡影子是否存在）后再决定 `Generate`/`SpawnPlayer` 的先后顺序。
- **重构风险**：**中**——跨 3 个场景的组件字段迁移，且影子投影算法涉及 3D 几何，改错会导致影子位置/缩放变化。建议先只做 `try/finally` + `TryProjectToCurtain` + `OnDisable` 对称清理，再考虑拆组件。
- **对后续扩展的实际价值**：高——幕前玩法与影子表现解耦，便于单独调整出生点或影子材质。

### P2-2 收敛 `Movable` 的封装与 `CastSpawner` 的跨类写入

- **重构前现状**：`Movable.cs:10-20` 全 public 字段、`InitPos` 带 public setter；`CastSpawner.cs:57-69` 生成后写 7 个字段并覆写 `InitPos` 修正 `Awake` 时序；`MoveController.cs:64-73` 直接读全部边界（D-10）。
- **重构后目标结构**：`Movable` 提供 `Configure(Boundary, bool movable, Vector3 origin)` 之类单一入口并做参数校验；字段改为 `[SerializeField] private` + 只读属性；`CastSpawner` 只调 `Configure`，不再直接触碰位置/边界字段。
- **涉及脚本**：`Presentation/Movable.cs`、`Presentation/UI/CastSpawner.cs`、`Presentation/MoveController.cs`。
- **解决什么问题**：消除隐藏时序契约（"实例化后必须覆写 InitPos"）与无校验的公共可变状态。
- **是否影响现有功能**：行为等价；需验证 29 个 paper 预制体在 Inspector 中序列化字段仍可正常编辑（字段名不变、仅访问级别变化，Unity 序列化兼容）。
- **重构风险**：低~中。
- **对后续扩展的实际价值**：中——新增放置方式（拖拽、脚本生成、存档恢复）时不再各自记忆边界设置顺序。

### P2-3 收敛 `playerMove` 的硬编码、状态位与适配层职责

- **重构前现状**：`playerMove.cs` 232 行，混有 2D 移动、门换关、相机名查找、出屏恢复、Gizmo；标签/动画参数/相机名硬编码 20 余处；6 个状态位在 3 处重置；`CheckOutOfScreen():186` 未判 `rb`（D-07）。
- **重构后目标结构**：
  - 把 Tag、动画参数名、重力/出屏阈值等改为 `[SerializeField]` 或集中常量；
  - 相机引用改为 Inspector 注入（与 `CameraController.screenCam` 单一来源）；
  - `rb == null` 在 `Start` 中作为致命错误禁用组件，统一守卫；
  - 用一个小状态结构/枚举收敛 `movingR`/`movingL`/`isjumping`/`jumpNow`，统一状态重置入口；
  - **可选（需谨慎）**：把纯移动/跳跃速度计算下沉为 `Logic` 中的纯函数/账本，`playerMove` 只负责喂 `InputSnapshot` 与写回 `Rigidbody2D`/`Animator`，使 `AGENTS.md` §2 的分层意图落地。
- **涉及脚本**：`Presentation/playerMove.cs`、（可选新）`Logic/PlayerMotion.cs`、`Assets/Resources/prefabs/rooster.prefab`（若新增序列化字段需用户核对/填写）。
- **解决什么问题**：消除空引用路径、降低改名导致的静默失效、让移动逻辑可独立验证。
- **是否影响现有功能**：目标行为等价；注意保留"幕后操作方向与幕前屏幕相反"的镜像映射（`playerMove.cs:123-125`）。
- **重构风险**：中——物理手感敏感，修改后需实机测试跳跃、落地、翻转、出屏重置、碰门。
- **对后续扩展的实际价值**：高——后续加入冲刺/二段跳/状态机时有清晰落点，且符合项目既定分层。

### P2-4 修复装配失败根、Gizmo 命名空间与投影异常保护

- **重构前现状**：`GameRoot.AttachPending` 异常处理未移除失败根（D-13）；`TagSelectorDrawer` 无命名空间（D-14）；`CreatShadow.Generate` 临时旋转无 `try/finally`（D-06）；`OnEnable`/`OnDisable` 订阅配对正确但静态事件有回归风险（R-06）。
- **重构后目标结构**：`catch` 中 `UnregisterSceneRoot(batch[i])`；给 `TagSelectorDrawer` 加 `namespace Unfinished.Editor`；用 `try/finally` 保护旋转恢复；在 `AGENTS.md` §8 固化"新增静态事件订阅必须成对"的检查项。
- **涉及脚本**：`Presentation/Root/GameRoot.cs`、`Editor/TagSelectorDrawer.cs`、`Presentation/CreatShadow.cs`。
- **解决什么问题**：错误隔离、命名边界、异常安全。
- **是否影响现有功能**：无（正常路径行为不变）。
- **重构风险**：低。
- **对后续扩展的实际价值**：中——提高门禁未覆盖区域的健壮性。

---

## 5. P3 — 输入与驱动统一（需用户决策后再动）

### P3-1 决策输入双轨：启用 `InputSys` 或删除 `.inputactions`

- **重构前现状**：`Generated/InputSys.cs`（1860 行）与 `InputSys.inputactions` 全工程零引用，实际按键硬编码在 `InputProvider.Tick()`（D-04）。
- **重构后目标结构（二选一）**：
  - **方案 A（推荐，若计划支持改键/手柄）**：`InputProvider` 改用 `@InputSys` 生成的 `Player`/`UI` action 读取 `Move`/`Jump` 等，并保留 `RenderSnapshot`/`Snapshot` 双快照契约与外部接口不变；清理 `.inputactions` 中未使用的 action（如 `Look`/`Attack`/`Crouch`）。
  - **方案 B（推荐，若保持纯键盘鼠标个人原型）**：在 Unity 编辑器中删除 `InputSys.inputactions` 与 `Generated` 程序集，`InputProvider` 的键位抽成可配置映射结构；不再维护生成物。
- **涉及脚本 / 资源**：`Presentation/Input/InputProvider.cs`、`Presentation/Input/InputSys.inputactions`、`Generated/InputSys.cs`、`Generated/Unfinished.Generated.asmdef`、`Presentation/Unfinished.Presentation.asmdef`、`ProjectSettings/EditorBuildSettings.asset`。
- **解决什么问题**：消除双轨输入与非单一事实来源。
- **是否影响现有功能**：方案 A 需核对每个 action 的绑定与现有 `q/e/r/t`、`tab`、空格一致；方案 B 不改变按键行为，但需编辑器清理资产与 asmdef 引用。
- **重构风险**：中~高（涉及程序集引用与 Unity 生成物，必须遵守 `AGENTS.md` §3 禁手改 `Generated/` 与 `.meta`，所有删除在编辑器完成）。
- **对后续扩展的实际价值**：高（方案 A）或 中（方案 B，减少维护面）。

### P3-2 统一 `CameraController` 的时间源与驱动方式

- **重构前现状**：`RenderTick` 用注入的 `unscaledDeltaTime`，但 `FlyIntoScreen`/`FlyBack` 协程自读 `Time.deltaTime`（D-11）。
- **重构后目标结构**：把飞行插值状态机并入 `RenderTick(float deltaTime, in InputSnapshot input)`，使用同一个注入 `deltaTime`，移除两个协程与 `isSwitching` 手工互斥标志；`EventCenter.CallChangeCamera` 仍在飞行结束帧发布。
- **涉及脚本**：`Presentation/CameraController.cs`。
- **解决什么问题**：统一时间源与驱动模型，消除暂停时相机卡住与中断状态残留风险。
- **是否影响现有功能**：飞行曲线与 0.6 秒时长保持不变，实际观感需实机验证（U-03）。
- **重构风险**：中（相机切换是幕前玩法入口，且 `mainStartPos`/`mainStartRot` 跨协程状态需正确迁移）。
- **对后续扩展的实际价值**：中——后续若加暂停、镜头震动或多次连续切换，状态机比协程更可控。

### P3-3 补齐 `GameRoot` 生命周期对称与 `InputProvider` 跳跃缓冲契约

- **重构前现状**：`GameRoot` 只在 `Awake` 创建 `InputProvider`、`OnDisable` 置空，重新启用后静默失效（R-02）；`_jump` 跨帧锁存语义未文档化（R-07）。
- **重构后目标结构**：`OnEnable` 惰性重建 `InputProvider`；在 `InputSnapshot` 与 `InputProvider.BeginStep` 注释中明确"跳跃输入缓冲到最近一个物理步"的契约。
- **涉及脚本**：`Presentation/Root/GameRoot.cs`、`Presentation/Input/InputProvider.cs`、`Logic/Input/InputSnapshot.cs`。
- **解决什么问题**：消除生命周期不对称与隐式输入行为。
- **是否影响现有功能**：正常路径无变化。
- **重构风险**：低。
- **对后续扩展的实际价值**：低~中。

---

## 6. P4 — 暂缓与明确不做（避免过度设计）

| 建议 | 结论 | 理由 |
| --- | --- | --- |
| 引入通用 `EventBus<T>` / 消息框架 | **不做** | `AGENTS.md` §10 明确当前尚无 EventBus；6 组事件、9 个脚本的规模用静态 `EventCenter` 足够，收口语义（P1-2）即可 |
| 为 `Movable`/`CastSpawner`/`MoveController` 引入抽象接口层 | **不做** | 只有一种 `Movable` 实现，接口不会带来收益，直接提供 `Configure` 方法（P2-2）即可 |
| 把 3D 纸片与 2D 影子统一到一套物理系统 | **不做** | 3D 射线拾取 + 2D 平台跳跃是皮影戏玩法的合理分工，且 `Curtain`(6)/`Ground`(9) 层配置一致，属于正确设计 |
| 建立自动场景装配 Editor 工具 | **禁止** | `AGENTS.md` §3 明确禁止写/恢复改场景或预制体的 Editor 工具；三关重复配置（D-15）只能由用户在编辑器整理为舞台骨架预制体 |
| 为 `InputSys.cs` 调整注释预算或手改生成物 | **禁止** | `AGENTS.md` §3 明确 `Generated/` 一律禁改 |
| 拆分 `MatSprite_SO.cs`/`ISceneRoot.cs` 中的多个配套类型 | **不做** | 属于风格偏好 S-03，与 Unity 序列化配套类型就近定义是合理做法 |
| 重命名 `playerMove`/`CreatShadow`/`MOVABLE` | **暂缓** | 纯粹风格偏好 S-01，收益低且触及场景/预制体引用；若要统一命名，建议与 P2-1/P2-3 的结构改动一并做 |
| 删除 `enableShadowAlpha` 透明度功能 | **暂缓** | 三关当前均为 0（关闭），但功能实现完整且含 Gizmo；先与用户确认是否需要，再决定清理（否则属于有效代码） |

---

## 7. 每项建议与问题的对应关系

| 问题编号 | 对应阶段/条目 |
| --- | --- |
| D-01 | P0-1（立即修复）；中期 P1-2 / P2-2 收口索引契约 |
| D-02 | P1-1 |
| D-03 | P1-2 |
| D-04 | P3-1 |
| D-05 | P2-1 |
| D-06 | P2-1 / P2-4（`TryProjectToCurtain` + `try/finally`） |
| D-07 | P2-3 |
| D-08 | P1-3 |
| D-09 | P1-4 |
| D-10 | P2-2 |
| D-11 | P3-2 |
| D-12 | P0-3 |
| D-13 | P2-4 |
| D-14 | P2-4 |
| D-15 | P0-2 / P0-3；场景骨架预制体由用户手工执行（P4） |
| R-01, U-01 | 实机验证后决定 P2-1 的生成顺序 |
| R-04 | P2-1 |
| R-02, R-07 | P3-3 |
| R-05, R-03, R-06 | 暂保留，按 P1/P2 规范约束新增代码即可 |
| U-02 | P1-1 前后实机验证 |
| U-03, U-04 | P3-2 / 暂保留 |

---

## 8. 验收口径（每个阶段结束后）

1. `pwsh Tools/compile-gate.ps1` → `GATE OK`（0 error、警告不超基线、无新增越层/游离文件/驱动违规）。
2. `pwsh Tools/comment-lint.ps1` → `LINT OK`（预算只降不升，无白名单外 XML 标签）。
3. Unity 编辑器内编译 0 error，且无新增序列化引用丢失（`None` 字段）。
4. 主流程实机走查：Level_1 开场对话 → 生成菜单点击放置 → 幕后 WASD/QE/RT 移动 → Tab 切幕前 → 公鸡跳跃/落地 → 碰门换关至 Level_2/3 → 切回幕后。
5. 特别核对 P0-1 修复效果：Level_2 点击 3 个图标分别生成 `L2_Plank`/`L2_Rack`/`L2_Vat`；Level_3 点击图标 0 生成 `L3_Plank` 且不再出现索引越界报错。
