# 01 统一 CastSpawn 数据入口

- **日期**：2026-12-24
- **涉及脚本**：`Assets/Scripts/Logic/EventCenter.cs`、`Assets/Scripts/Data/CastSpawn_SO.cs`、`Assets/Scripts/Presentation/UI/CastSpawner.cs`、`Assets/Scripts/Presentation/UI/CastIconList.cs`、`AGENTS.md`
- **重构目标**：把 `CastSpawn_SO` 的场景双引用收口为 `CastSpawner.config` 单一入口，图标改为路径按需加载，消除图标与生成物错位的结构性成因
- **状态**：已落盘
- **门禁基线**：`compile-gate` / `comment-lint` `sealedAt: 00ff082`（2026-12-24，6 个程序集、23 个手写 `.cs`、3,164 注释字符、0 warning）

## 1. 重构方案与关键改动

- **改动前问题**：
  - `CastIconList.config` 与 `CastSpawner.config` 在场景中各持有一份 `CastSpawn_SO` 引用，靠人工对齐下标；P0-1 只修正了三关数据（D-01），并未消除配置漂移的结构性成因。
  - `CastSpawnPair.icon` 直接引用 Sprite 资产，UI 图标与资源强绑定；Level_1 的两张图标是 `spriteMode: 2`（Multiple），含命名子 sprite `Plank_Color_0` / `Stone_Color_0`。

- **开发者原始方案**（保留原意）：
  - 「单一所有者：`CastSpawner.config` 作为唯一序列化入口」
  - 「config 由 icon 直接为 sprite 改为 string 图片路径」
  - 「Scroll View Start 时发送事件请求数据，CastSpawner 接收事件并发送包含 icon 路径字符串的列表，CastIconList 根据路径调用 Resources.Load 加载图片」
  - 「后续等 UI 摆放影子明确组合根后，可改为由组合根将数据装配给 UI」
  - 阶段 1 决策：「事件过渡」「按名匹配」「请求由 `CastIconList.Start` 发出」「带路径+名称」

- **AI 补充与讨论**（遗漏的依赖 / 边界 / 耦合点 / 替代方案 / 风险）：
  - **激活时序**：场景中 `Scroll View` 初始 `m_IsActive: 0`，`CastIconList` 挂在其子节点 `Content` 上；`Start` 实际在开场对话结束、`SpawnMenuControl.Apply()` 把 `spawnMenu` 激活后才运行。由 `CastIconList.Start` 自己发请求，既是请求方也是回复消费方，避免依赖多个 `Start` 的执行顺序，也无需为 Scroll View 新增组件（开发者采纳）。
  - **按名匹配**：`Resources.Load<Sprite>(path)` 对 Multiple 贴图只保证返回第一个子 sprite，无法精确寻址 `Plank_Color_0` / `Stone_Color_0`；约定 `Resources路径#子图名`，带 `#` 时用 `Resources.LoadAll<Sprite>(path)` 按 `sprite.name` 匹配（开发者采纳）。
  - **载荷诊断性**：只回传路径字符串会丢失 `castName`，日志只能报索引；载荷补 `Name` 字段（开发者采纳）。
  - **门禁约束**：`Logic/EventCenter.cs` 注释预算为 0 且容差 0，新增事件与结构体一律不加注释，契约注释落在 `CastSpawner` / `CastIconList`。
  - **静态事件生命周期（R-06）**：`EventCenter` 静态事件不随场景卸载清空，所有订阅 `OnEnable`/`OnDisable` 必须成对。
  - **替代方案**：`CastIconList` 直接持有 `CastSpawner` 引用调 `GetIconPaths()`，无需两条事件、类型安全；开发者选择事件过渡以便将来由组合根替换，未采用。

- **最终确认方案**（明确区分）：
  - **采纳**：`CastSpawner.config` 单一所有者；`CastSpawnPair.icon` → `iconPath: string`；`RequestCastIconPaths` / `CastIconPathsProvided` 两条过渡事件，载荷 `CastIconEntry(Name, IconPath)` 数组且顺序严格等于 `config.casts`；`CastIconList.Start` 发请求、`OnEnable` 订阅回复、`Rebuild` 按路径与 `#子名` 加载并在失败时打含索引/名称/路径的 `LogError`；`AGENTS.md` §4 同步 Resources 路径口径。
  - **暂不处理**：`CastIconList` 对 `SpawnCastByIndex` 的空订阅（P1-4）；组合根装配 UI 数据（待 UI 摆放影子的组合根明确后再做，届时撤掉两条过渡事件）。

- **AI 补充的边界 / 风险点**：
  - 路径为字符串，失去 Inspector 拖拽校验与编译期检查，拼错只在首次激活时以 `LogError` 暴露；三份 SO 的 6 条 icon 路径需开发者在编辑器重填。
  - 数组顺序即索引的隐式协议仍需维持：`CastSpawner` 必须按 `config.casts` 原序构造数组，不做筛选或重排。
  - 切 Tab 幕前/幕后会让 `Scroll View` 反复 `SetActive(false/true)`，`Start` 只执行一次不会重复建图标；若将来改成「每次激活重建」，必须改为在 `OnEnable` 重新请求。

- **实施记录**（实际改动文件与核心逻辑变更点）：
  - `Logic/EventCenter.cs`：新增 `readonly struct CastIconEntry { Name, IconPath }`、`RequestCastIconPaths` / `CallRequestCastIconPaths`、`CastIconPathsProvided` / `CallCastIconPathsProvided`。
  - `Data/CastSpawn_SO.cs`：`icon: Sprite` → `iconPath: string`，Tooltip 写明路径基准与 `#子名` 格式。
  - `Presentation/UI/CastSpawner.cs`：`OnEnable`/`OnDisable` 成对订阅/退订 `RequestCastIconPaths`，`OnRequestCastIconPaths` 按 `config.casts` 顺序构造 `CastIconEntry[]` 并发布。
  - `Presentation/UI/CastIconList.cs`：删除 `config` 字段；`Start` 发请求；`OnEnable`/`OnDisable` 成对订阅/退订 `CastIconPathsProvided`；`Rebuild(CastIconEntry[])` 用 `LoadIcon` 加载 Sprite，失败打 `LogError`。
  - `AGENTS.md` §4：补充「图标可按 Resources 相对路径配置、按需加载」。
  - 与确认计划的偏离：无。

- **验证结果**：

| 验证项 | 结果 | 说明 |
| --- | --- | --- |
| `pwsh Tools/compile-gate.ps1` | 通过 | 6 个程序集 0 error / 0 warning，无越层 / 游离文件 / 驱动违规 |
| `pwsh Tools/comment-lint.ps1` | 通过 | 3,164 字符（与基线一致，未新增注释），硬超标 0 / 容差区 0 |
| 关键功能回归 / Unity 生命周期与引用 | 未执行 | 代码层已核对订阅成对与激活时序；需开发者在编辑器填写 6 条 `iconPath`、清除三关 `CastIconList.config` 后实机走查 |

## 2. 架构权衡（Trade-offs）

- **优点 / 收益**：
  - （我的思考）统一数据入口；`CastIconList` 只需知道图片路径和顺序，无需知道其他 SO 中的东西如预制体、摆放位置。
  - （AI 补充）图标与 SO 资源解耦，SO 更接近纯文本配置、便于版本 diff；下标契约从「两处人工对齐」收敛到单一数据源；`CastIconEntry` 放在 `Logic/EventCenter.cs`，符合 `AGENTS.md` §10「跨层共享事件结构体放 Logic 统一文件」。

- **代价 / 妥协**：
  - （我的思考）可能的事件发送顺序不对、事件注册和注销不成对、新增了两个事件。
  - （AI 补充）
    - 路径字符串无编译期与拖拽校验，错误只能在运行时由 `LogError` 暴露；`Resources.LoadAll` 在首次激活时有数组分配，但只在初始化按条数执行，非热路径，不触发 0 GC 约束。
    - 两条静态事件带来额外订阅/退订配对与心智负担，委托链不随场景卸载清空（R-06）；若场景切换途中请求与回复错位，表现为图标不出现且无编译期报错。
    - 数据接口收窄为「路径 + 名称」，UI 不再接触 prefab / 摆放位置等字段，这既是收益也意味着 UI 侧无法自行扩展图标表现（如按预制体推断尺寸），需经 `CastSpawner` 增补载荷。
    - 顺序协议仍是隐式契约：未来若对图标列表做筛选、排序或分组，UI 下标与 `CastSpawner` 的下标会再次失配。
    - 一次性迁移成本：三关 `CastIconList.config` 需清除、三份 SO 的 6 条 `iconPath` 需重填。

- **备选方案与放弃原因**：
  - 维持双引用、仅修数据（P0-1）：无法防止后续配置漂移，放弃。
  - `CastIconList` 直接持有 `CastSpawner` 调 `GetIconPaths()`：机制更少、类型更安全，但开发者选择事件过渡以便后续由组合根替换，未采用。
  - 将 Level_1 两张 Multiple 贴图改为 Single 后直接 `Resources.Load<Sprite>`：会牺牲图集多子图扩展能力，未采用。
  - 由组合根直接装配 UI 数据：长期更优，但 UI 摆放影子的组合根尚未明确，暂缓至后续阶段。

## 3. 面试反问与复盘

> 2026-12-24 阶段 4 面试，阶段 5 按「归档」指令落盘。以下严格区分「我的回答要点」与「面试官点评 / 补充」，AI 提供的知识不代表已掌握。

### Q1: 一次性 `Start` 请求 + 静态事件回复，在两端激活顺序变化时如何失效、如何改？

- **我的回答要点**：
  - 「可能是 List 发请求事件时 spawner 还未激活，请求事件没有接收者，也无人发数据，list 一直收不到数据，一直不显示 UI 按钮因为无数据」
  - 「可以改为新增场景组合根，场景常驻，一开始就能拿到数据并将数据给 list 和 spawner」
  - 追问「组合根从哪拿数据、两端如何装配」：「组合根调用两者的 attach 方法传参，因为组合根就是用来装配的，用事件多余了」
  - 追问「Scroll View inactive 时 Attach 直接调 Rebuild 是否可行」：「Rebuild 不能被运行，因为它包含了 unity 组件，此时 Scroll View 仍处于 inactive 会被拦下，只有在 active 时才是有效的」；「如果拆开来 attach 时 list 只存数据、start 时再根据数据创建按钮，可行，因为纯函数走的是 C# 生命周期，但是这样不太好，生命周期隐含在底层而不是明确的，容易出 bug，比如某 mono 注册了一个纯函数到事件中，mono 的 gameobject inactive 时触发事件，函数仍会被调用」
  - 追问「区分消息回调与 C# 调用，逐条判断三处 API」：「inactive 时 Unity 消息回调不会被执行，普通 C# 方法调用可以被调用执行」；「1. Instantiate 失败 2. 失败 3. 失败；为什么不清楚」
  - 带提示重判：「1. Unity 消息回调 我想会的；2. inactive 跟随父物体；3. 是 false，意味着找不到 inactive 的 icon」

- **面试官点评 / 追问**：
  - 失效分析与「组合根持有 `CastSpawn_SO` 并在 `Attach` 传参装配」方向正确；「静态事件无缓冲、无回放，`Invoke` 时订阅为空即静默 no-op，`Start` 只跑一次不会重试」分析准确。
  - 关于「inactive 的 MonoBehaviour 上注册 C# 委托仍会被静态事件触发」的反例判断准确，击中了 R-06 的风险本质。
  - 纠正：「Rebuild 含 Unity 组件所以被拦下」是把 active 门控过度外推。Unity 只拦截**消息回调**（`Awake` / `Start` / `OnEnable` / `Update` / `OnDisable` / `OnTriggerEnter2D` 等由引擎分发的魔术方法），不拦截普通 C# API 调用（`Instantiate` / `GetComponent` / `Resources.Load`）。
  - 三处 API 结论：`Instantiate(iconPrefab, transform)` **成功**（新 `icon` 随父级 inactive）；`icon.GetComponent<CastIconButton>()` **成功**（直接查组件表）；`icon.GetComponentInChildren<Image>()` **返回 null**（默认 `includeInactive = false`，`icon` 自身 inactive）。实际后果是 `if (image != null)` 静默跳过，图标保留 prefab 默认图且不触发 `LogError`。因此组合根在 `Attach` 调 `Rebuild` 可行，但须改成 `GetComponentInChildren<Image>(true)` 或把建按钮推迟到激活后。
  - **更推荐的表达**：先说「active 门控作用于引擎消息分发」，再按具体 API 的默认参数与对象 active 状态逐条判断，而非整体断言「含 Unity 组件就不能运行」。

- **需要进一步学习的内容**：`GetComponentInChildren(bool includeInactive)` 等 Unity API 的过滤参数语义；Unity 消息分发与直接方法调用的分界。

### Q2: 下标链路在 UI 过滤 / 重排时如何撕裂？如何改成显式标识？

- **我的回答要点**：
  - 「要实现『Level_2 只显示后两个图标（L2_Rack、L2_Vat）』可以删掉第一条 SO」
  - 「要实现『图标显示顺序与生成顺序不同』当前无法做到」
  - 「CastIconEntry 增加 enum id 项用于标识生成的皮影类型，int index 标识显示顺序；SpawnCastByIndex 改成传入 enum，对应改放置皮影和 SO」
  - 追问反例推演：「第 0 对应 plank，index=0；第 1 对应 rack，index=1；vat 不能被点到」
  - 权衡对比：「enum 新增/改名要重新编译，但名称确定不会拼错/误用；字符串 castName 新增/改名容易，但很可能出现拼错导致匹配不上；我会选 enum，如果策划要新增，可以用配表的方式动态生成 enum」
  - 再追问后：「1. 不能，运行时动态生成的，不在运行时已编译的内容里，但不知道 IL2CPP / AOT 是什么；2. 实质是将重编译的权限发给策划，配表完成即可重编译，不清楚是否有第三种方案」

- **面试官点评 / 追问**：
  - 故障链逐环推演完全正确（`icon.name` 0/1 → `OnClicked` 的 `index` 0/1 → `config.casts[0/1]` 生成 `L2_Plank`/`L2_Rack`，`L2_Vat` 不可达）；「当前无法做到显示顺序 ≠ 生成顺序」判断正确，根因是 `i.ToString()` 把两者绑死。
  - `enum` 与字符串 ID 在新增/改名/编译期校验三个维度的权衡判断准确；「实质是把重编译权限发给策划」总结到位。
  - 纠正：「删掉第一条 SO」实为删 `CastSpawn_SO_L2.asset` 的一条配置条目，属于改数据源，回避了 UI 列表与生成表不一致的前提；`enum` 与既有合理设计「新增配置条目通过 SO 资产即可生效」存在冲突。
  - **AOT / IL2CPP 补充**：AOT（Ahead-Of-Time）＝运行前预先编译，与 JIT 相对；IL2CPP 是 Unity 把 C# IL 转译成 C++ 再编为原生码的后端。iOS / WebGL / 主机等 AOT 平台不允许运行时生成并执行新的托管类型，故 `Reflection.Emit` 打包后不可用；叠加「静态类型引用要求编译期已知成员」，运行时动态 enum 不成立。
  - **第三种方案补充**：稳定 ID 仍作为**数据**存在 SO 里（如 `string castId` 或复用 `castName`），把拼写/重复校验从编译期移到**编辑器期**（只读 Inspector 从 `CastSpawn_SO` 列出合法 ID 供选择，项目已有 `TagSelectorDrawer` 先例），运行时按 ID 匹配 `CastSpawnPair`；放弃编译器强制，换来「策划改配表不重编译」。
  - **更推荐的表达**：结论先行——「下标把显示顺序与生成身份绑死，应改用稳定 ID 解耦；代价是 ID 校验落在编译期（enum）还是编辑器期（字符串 ID + 下拉校验）」。

- **需要进一步学习的内容**：AOT / JIT / IL2CPP 基本原理；编辑器期数据校验替代编译期校验的设计手法。

### Q3: `Resources.Load` 与 `LoadAll` 的差异，以及图标规模扩大后的性能与内存

- **我的回答要点**：
  - 「1. load 只会加载第一个匹配到的图片，loadall 才会加载所有的；按名匹配是因为我指定了要 multiple 的其中一个」
  - 「2. 反复加载/卸载重复资源 CPU 加载负荷大、堆可能爆了、内存可能不够；Resources.load 是同步加载，必须加载完才能运行下一行代码，加载时间久会表现为程序运行变卡；可以用异步加载，或者进入场景时即缓存所有图标」

- **面试官点评 / 补充**：
  - Multiple 贴图下 `Load<Sprite>` 只返回第一个子 sprite、`LoadAll<Sprite>` 返回全部，因此 `#子名` 必须靠 `LoadAll` 按 `name` 精确匹配——答对；同步加载阻塞主线程及异步/预缓存对策——答对。
  - 纠正：`Resources.Load` 对已加载资产**有缓存**，不是每次重建都从磁盘重读。200 个图标反复重建的真实开销是 `LoadAll` 每次新建 `T[]`、`Substring`/`IndexOf` 临时字符串分配、200 次 `Instantiate`/`Destroy` 与 UGUI 布局重建；首次加载的同步阻塞只在缓存未命中时发生。已加载贴图常驻直到 `Resources.UnloadUnusedAssets()` 或 `Resources.UnloadAsset()`，属单调增长，不是反复读写磁盘。
  - **更优落点**：组合根 `Attach` 时一次性把图标按 `path#name` 缓存进 `Dictionary<string, Sprite>`，重建时只读缓存、零 `Resources.Load*`；若未来需要热更或显式释放，再迁 Addressables（基于 AssetBundle + catalog，以地址/标签定位，`LoadAssetAsync` 返回 `AsyncOperationHandle` 并做引用计数，`Release` 显式释放；代价是 Group 配置与构建流程、异步与释放配对管理）。
  - **问答补充（选项的 active/inactive 思路）**：「切视角 inactive、切回 active，不必重复实例化」正是当前实现——`SpawnMenuControl.Apply()` 对 `SpawnMenu`（Scroll View）`SetActive`，`CastIconList.Rebuild()` 只在 `Start` 跑一次；Q3 的「每次切 Tab 重建」是假设需求变化的情景题，不是现状。`CastIconButton.hideOnClick` 使点击过的图标保持隐藏，属于 P1-4 产品决策。
  - **需要进一步学习的内容**：`Resources` 缓存与卸载语义；Addressables 句柄与 `Release`；UGUI 布局重建成本。

### 面试总结

- **已考察的知识领域与问题**：Unity active 门控（消息回调 vs 普通 API）、静态事件时序与无缓冲语义、组合根装配与数据所有权、下标契约 vs 稳定标识、编译期类型与 AOT 边界、Resources 加载与性能。
- **回答准确、有依据的部分**：静态事件丢失请求与 `Start` 不重试；组合根持有 `CastSpawn_SO` 并传参装配；消息回调 vs C# 调用的分界；`GetComponentInChildren` 默认 `includeInactive = false`（提示后自行推对）；下标链路故障逐环推演；`enum` 与字符串 ID 的权衡；同步加载阻塞主线程。
- **回答不完整或存在错误的部分**：曾把 inactive 时三处 API 全判失败，未区分具体 API 参数语义；「动态生成 enum」混淆编译期与运行时类型；对 Resources 缓存与重复重建开销的归因偏笼统（「反复加载/卸载」「堆可能爆」未落到数组分配与 Instantiate/Destroy）。
- **暴露的知识盲区 / 后续学习主题**：AOT / IL2CPP 基础概念；`Resources` 缓存与卸载语义；编辑器期校验替代编译期校验的设计手法；Addressables 与 `Resources` 的取舍。
- **能否独立解释设计（而非复述 AI 建议）**：能独立给出正确方向（组合根传参、稳定标识、静态事件风险、同步阻塞），不是复述 AI 建议；但在「具体 API 语义」与「编译期 vs 运行时类型」上需追问后收敛，概念框架已建立、细节仍需打磨。
