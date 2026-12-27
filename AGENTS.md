# AGENTS.md

> 本文件是所有参与 **AnUnfinishedScene** 工程的 AI Agent 的**最高行为宪章**，也是注释纪律的准绳。  
> 任何代码生成、修改、重构必须严格无条件遵守以下纪律。  
> `Docs/工程/注释规范.md` 是本文件 §7 的展开细则（预算口径、命令、反例对照）：两者冲突时**以本文件为准**，  
> 它只许细化、不许放宽 §7 的红线。
>
> **状态**：本宪章与 `Tools/` 门禁从 CogworkDancers 工程迁入，2026-12-17 完成首次改造；  
> 2026-12-24 按 `Refactoring_Plan.md` P0 完成纠偏：脚本迁入 6 个 asmdef、命名空间统一为 `Unfinished.*`、  
> `GameRoot` 收敛唯一 `Update` / `FixedUpdate`，两份基线按当前 23 个手写 `.cs` 重封（`00ff082`）。  
> 孤儿脚本按可达性删除，需要时从 git 或 CogworkDancers 找回。

工程底盘：Unity **6000.3.24f1**（Unity 6）、**2D** + URP 17.3、Input System 1.20、**6 个 asmdef**  
（`Unfinished.Foundation` / `Unfinished.Data` / `Unfinished.Logic` / `Unfinished.Presentation` / `Unfinished.Generated` / `Unfinished.Editor`，  
程序集边界由编译器兜底；命名空间根为 `Unfinished.`）。编辑器工具程序集 `Unfinished.Editor` 见 §3。

项目形态：**个人开发**。没有策划 / 美术交接流程、没有测试、没人 review —— 本文件与 `Tools/` 两个门禁脚本  
就是唯一的把关人，所以门禁必须自己跑、结论必须自己认。

---

## 1. 唯一机器判据：编译门 (Compile Gate)

你在本工程的任何代码改动，最终的唯一验收标准是执行并全绿通过：

```bash
pwsh Tools/compile-gate.ps1
```

- **通过判据**：**0 error**（每个 asmdef 一个程序集，逐个编到 0 error）。
- **警告基线**：记在 `Tools/compile-gate.json`，2026-12-24 重封（`sealedAt: 00ff082`），当前**空表**。
  - **新增任何 warning 视为不合规**，不许用 `#pragma warning disable` 掩盖。
  - `MSB3277`（`System.Net.Http` 版本冲突）来自引擎自带的 netstandard shim，与代码无关，不作为判据。
- 为什么不能裸 `dotnet build`：csproj 的 `<Compile>` 清单只由 Unity 重新生成，新增/改名文件后它就是过期的，  
  裸 build 会**漏编**（门是绿的、编辑器里一片红）。门禁现场按 asmdef 重扫文件表，生成  
  `Temp/compile-gate/<程序集名>.csproj` 再编，并顺带验 §2 的越层与 §5 的"只有 GameRoot 有 Update / FixedUpdate"。
- 当前实测（2026-12-24）：6 个程序集、24 个 `.cs`（`Presentation` 15 / `Logic` 3 / `Data` 3 / `Editor` 1 /  
  `Foundation` 1 / `Generated` 1；`Generated` 的生成物不计入注释预算），**0 error / 0 warning**。
- 编辑器内编译同样必须 0 error；两者不一致时以编辑器为准并回头查出原因。

---

## 2. 四层分层与边界铁律

层次依赖具有严格单向性：`Presentation ➔ Logic ➔ Data ➔ Foundation`。

```text
  [Unfinished.Presentation]  ← 表现层/组合根/MonoBehaviour/物理探针/输入采样/相机/调试绘制
              │
              ▼
    [Unfinished.Logic]       ← 纯业务逻辑/状态机/移动账本/输入快照（严禁碰场景）
              │
              ▼
    [Unfinished.Data]        ← 配置 SO（MatSprite_SO / CastSpawn_SO / Dialogue_SO）与纯数值定义
              │
              ▼
  [Unfinished.Foundation]    ← 纯地基：Singleton，谁都能引它
```

物理目录与命名空间严格对齐：`Assets/Scripts/{Foundation,Data,Logic,Presentation}/**` ↔ `Unfinished.{Foundation,Data,Logic,Presentation}.**`。

| asmdef                 | 目录                      | references（只许这些）                      |
| ---------------------- | ----------------------- | ------------------------------------- |
| `Unfinished.Foundation`   | `Scripts/Foundation/`   | （空）                                   |
| `Unfinished.Data`         | `Scripts/Data/`         | （空）                                   |
| `Unfinished.Logic`        | `Scripts/Logic/`        | `Unfinished.Foundation`、`Unfinished.Data`   |
| `Unfinished.Generated`    | `Scripts/Generated/`    | `Unity.InputSystem`（叶子层，谁都能引它，它不引任何人） |
| `Unfinished.Presentation` | `Scripts/Presentation/` | 上面四个 + `Unity.InputSystem` + `Unity.TextMeshPro` |
| `Unfinished.Editor`       | `Scripts/Editor/`       | `Unfinished.Data`（`includePlatforms = Editor`） |

### 🔴 边界由编译器兜底，但 asmdef 的 references 不是

`Foundation` 里 `using Unfinished.Logic` 现在**编译不过**——asmdef 没声明就看不见那个程序集，没有测试变红也没关系。  
唯一还能自己骗自己的地方是 **references 本身**：给 `Unfinished.Logic.asmdef` 加上 `Unfinished.Presentation`，  
编译器照样通过，分层却已经破了。所以：

- **不许为了让某段代码编过而给下层加反向引用**。真正需要的是把能力下沉成在 `Logic` 定义、由 `Presentation`  
  实现的接口，或者在 `Presentation` 里做适配，而不是拆掉边界。
- `compile-gate.ps1` 按「asmdef 所在目录 → 层序」查 references 方向，越层直接 FAIL，别指望没人看。
- 新 `.cs` 必须落在某个 asmdef 目录下。游离在外的文件会掉进 `Assembly-CSharp`，等于整层边界作废，门禁 FAIL。
- **asmdef 是源码**（要提交、要 review）；`*.csproj` / `*.sln` 是 Unity 的产物（见 §3），两者别混。

> **不许**建"一键建场景物体"的编辑器工具（原 `CogworkDancers` 工程的 `PlayerSceneSetup` / `EnemySceneSetup` /  
> `SceneSetupUtil` 即因违反 §3 而废弃，本项目不继承它们）。以后真要写编辑器工具，  
> 只许写**只读**的（Inspector 绘制、Gizmos、查询菜单），放 `Assets/Scripts/Editor/`（`Unfinished.Editor`）：  
> `includePlatforms = Editor`，references 只引真正用到的那几层，**不许**顺手引 `Unfinished.Presentation`。  
> 当前该程序集仅有 `TagSelectorDrawer.cs`（无命名空间，待 P2-4 补）。**不许**再建任何改场景 / 预制体的工具，见 §3「场景归你，AI 不写装配脚本」。

### 🔴 目录与 `.meta` 归 Unity 管，AI 只碰 `.cs`

- **严禁 AI 手写、编辑、删除任何 `.meta`**：`.meta` 一律由 Unity 导入时自动生成（新 `.cs` 只要落到磁盘，编辑器刷新就会补上）。  
  guid 是 56 字符 base64，手写错一位会被 `AssetDatabase` **静默忽略**，表现为引用丢失、预制体字段变 `None`，编译门完全查不出来。
- 重命名 / 移动 / 删除资源请在 Unity 的 Project 窗口里做（或用 Unity 的 API），不要用文件管理器或脚本批量搬目录——  
  `.meta` 不跟着走，等于把引用全掐断。

### 🔴 逻辑层纯净度纪律 (`Logic/`)

当前内容：`EventCenter.cs`（静态事件总线）、`SceneName.cs`（关卡名常量）、`Input/InputSnapshot.cs`（输入快照）。

- **严禁**继承 `MonoBehaviour`。
- **严禁**触碰场景对象（`GameObject`、`Transform`、`Component`、`Rigidbody`、`Collider`）。
- **严禁**直接读 `Time.time` / `Time.deltaTime`：时间与 Δt 由 `GameRoot` 逐帧注入（`RenderTick` / `FixedTick`）。
- 只允许 `Vector3`、`Mathf` 等纯值类型与纯数据定义；表现层能力若需跨层消费，在 `Logic` 定义接口、由 `Presentation` 实现。

---

## 3. 生成物与修改禁区 (Forbidden Zones)

### 🔴 不建备份文件 (No Backup Files)

**严禁创建任何备份文件**：`.bak` / `.bak2` / `.bak_xxx` / `*_backup_*.tar.gz` 等一律不建。  
工程已接入 git，版本回退靠 git（`git diff` / `git checkout` / `git stash`），不靠手工拷贝；  
改坏了就回 git，不许"先复制一份原件以防万一"。这条同样适用于 AI 与用户——见到备份文件视为违规，清理掉即可。

以下内容由工具生成或归引擎管，**严禁手动修改**（改了必丢）：

- **所有 `*.meta`** —— 一律由 Unity 自动生成，**AI 不许创建、编辑、删除**（连"顺手补一个新文件的 .meta"都不行）。
- `Library/`、`Temp/`、`obj/`、`Logs/` —— 编辑器缓存与构建产物（`Temp/compile-gate/` 是编译门的临时工程，同样不碰）。
- `*.csproj`、`*.sln`（`Assembly-CSharp.csproj` / `Unfinished.*.csproj`）—— 编辑器生成，切分支/换版本会被整份重写；  
  需要加程序集依赖时改 **asmdef 的 `references`**（那是源码），别改 csproj。
- `Assets/Scripts/Generated/`（`Unfinished.Generated`）—— InputActions 的生成物：`InputSys.cs` 由  
  `Assets/Scripts/Presentation/Input/InputSys.inputactions` 自动生成，别手写。  
  **一律禁改**：要动作就改 `.inputactions` 让生成器重写；`comment-lint.ps1` 已按目录名排除它，也不许为生成物调预算。
- `Docs/策划案/**` —— **策划案正本，只读**：不许改内容、不许改名、不许删、不许拿别的格式替代它。  
  它写的是设计意图（目标），代码写的是现状；两者不一致时不是"改策划案对齐代码"，  
  而是把差距记进 `Docs/说明/` 的 `.md`，按 §4.5 处理。

### 🔴 场景归你，AI 不写装配脚本 (No Scene-Building Editor Tools)

**不许写、也不许恢复任何"在编辑器里新建 / 修改 / 删除场景物体或预制体"的 Editor 脚本。**  
`PlayerSceneSetup` / `EnemySceneSetup` / `SceneSetupUtil` 这类一键装配工具就是因此删掉的，**不许重建**（换个名字也不行）。

- 原因：这类脚本改的是场景 YAML 与 `.meta` 引用，而 AI **跑不了编辑器、看不到结果**——写错了没人复核，  
  只会表现为"打开场景一片空 / 字段变 None / 序列化差异满屏"，编译门一条都拦不住。
- 需要动场景 / 预制体 / 材质时：**在对话里给操作清单**，由用户在编辑器里做。清单要能照着点：  
  打开哪个场景 → 选哪个物体（层级路径）→ 加什么组件 → 每个字段填什么值（带单位）→ 要不要存盘。
- 不许用 `[MenuItem]` 包一层偷偷改场景；也不许 `EditorSceneManager.SaveScene`、`PrefabUtility.SaveAsPrefabAsset`、  
  `Undo.*` 这类写操作，`ExecuteMenuItem("GameObject/…")` 同样算——那等于让 AI 替用户点菜单。
- **只读**的编辑器工具仍允许：自定义 Inspector 只画不改、`OnDrawGizmos` 调试、菜单里只查不写。  
  现有 `Assets/Scripts/Editor/` + `Unfinished.Editor.asmdef` 即按此口径使用。
- 运行时的装配走代码（`GameRoot` 注册场景根 → `Attach` 里建逻辑），不靠编辑器脚本预烤进场景。

---

## 4. 数据、调参与表现权责边界 (Data vs SO)

1. **配置 SO**：`Assets/Scripts/Data/` 下三份——`MatSprite_SO.cs`（影子贴图映射 `MaterialSpritePair`）、  
   `CastSpawn_SO.cs`（可放置皮影表 `CastSpawnPair`）、`Dialogue_SO.cs`（开场对话文本）；资产在  
   `Assets/Resources/Data/`（`MaterialSprite_SO_L1~L3`、`CastSpawn_SO_L1~L3`、`Dialogue_SO_1~3`，共 9 个），  
   由用户在 Inspector 里拖到组件字段（`CreatShadow.database`、`CastSpawner.config`、`DialogueUI.dialogue`）。
   - 归程序管辖：影子贴图/碰撞/排序、可放置皮影的 prefab/图标/边界/初始位置、对话文本。
   - 图标以 `Resources` 相对路径配置（`Multiple` 贴图用 `#子图名` 指定子 sprite），由 `CastIconList` 按需 `Resources.Load`。
   - 编辑器内实时生效，无需重编译；**所有调参数值只许落在 SO 里，不许散成代码里的魔法常量**。
   - 新增参数：先加字段 + 中文 `Tooltip` + `[Min]` / `[Range]` 约束，再在 asset 上调；  
     `Tooltip` 里写清**单位与量纲**和**边界**（0 表示什么），这是消费侧唯一能读到的契约。
2. **逻辑层只读不写 SO**：`Logic` 严禁在运行时改 SO 字段（会污染编辑器里的资产）。
3. **资源按需加载**：`Assets/Resources/Data/` 只放配置 SO，**不许**往里塞预制体；  
   预制体与材质由用户在场景 / SO 里直接引用（AI 不写装配脚本，见 §3），图标等按需加载资源可在 SO 里配 `Resources` 相对路径；  
   **严禁**在启动时全量预加载所有 Prefab / Material，也别为了省事把资源路径硬编码进逻辑层。
4. **接口防腐**：上层只依赖下层暴露的稳定接口，底层实现换签名时**由实现侧吸收**，不许把改动推到调用方；  
   当前跨组件协作以 `EventCenter` 与 Inspector 注入为主，暂无独立接口防腐层。
5. **策划案（`Docs/策划案/**`）只读**：那是设计意图的正本，**严禁修改、改名、删除**（见 §3）。  
   代码是实现、策划案是目标；不一致说明还没做到，把差异与取舍写进 `Docs/说明/` 的 `.md`，不要回写策划案。

---

## 5. 运行时驱动模型与生命周期 (Runtime Model)

- **唯一真单例**：全工程仅 `GameRoot` 为真单例（`Singleton<T>` + `DontDestroyOnLoad`）。  
  任何需要全局访问的服务挂到它上面，不许再开第二个单例。
- **驱动入口唯一**：
  - **严禁**在业务组件中私自编写 `Update()` / `FixedUpdate()`（当前全工程只有 `GameRoot` 有这两个方法：  
    `Update()` 先 `AttachPending()`，再 `_inputProvider.Tick()` 取 `RenderSnapshot`，以 `Time.unscaledDeltaTime` 分发 `IRenderTicked.RenderTick`；  
    `FixedUpdate()` 同样先 `AttachPending()`，经 `BeginStep()` / `Snapshot` / `EndStep()` 以 `Time.fixedDeltaTime` 分发 `IPhysicsTicked.FixedTick`；  
    `compile-gate.ps1` 的 `$driverAllow` 只放行 `Presentation/Root/GameRoot.cs`）。
- **场景根**：实现 `ISceneRoot` 并声明 `Order`（`SceneOrder.Entry` / `Player` / `World`），  
  自己向 `GameRoot.RegisterSceneRoot` 注册、在 `OnDisable` 注销。
  - `Attach` **必须幂等**：再调一次不能重建逻辑或叠加订阅。
  - 注册后**下一帧**才 `Attach`（别在注册当场就跑装配）；`Attach` 里再注册的根，下一帧继续。
  - 单个根抛异常不许拖垮其余根（`GameRoot` 会 `LogException` 后继续）。
  - 同 `Order` 按注册先后，因为插入用的是**稳定插入**而不是 `List.Sort`（`Sort` 不稳定会换位）。
  - `Attach` 前被销毁的根走 Unity 伪 null 判定，别用 `== null` 直接判接口引用。
- **UI 已接入（无 `UIMgr`）**：三关场景内各有一套 `Canvas` + `EventSystem`（`DialogueUI`、`CastIconList`、  
  `SpawnMenuControl` 等）；常驻全屏转场黑幕由 `TransitionMask` 在运行时自建 Canvas。  
  **严禁**再新增第二个 `AudioListener` 或额外 UI 摄像机；将来引入 `UIMgr` 时由其统一持有常驻层。

---

## 6. 高性能与 2D 避坑铁律 (0 GC & Guardrails)

1. **热路径 0 GC (Hot-Path 0 GC)**：  
   在 `FixedTick`、`RenderTick`、`AttachPending`、`BeginStep` / `EndStep`、`OnTriggerEnter2D` 等每帧或高频调用链中：
   - **严禁** LINQ。
   - **严禁**闭包分配与匿名 lambda（改用静态委托或成员方法）。
   - **严禁**每帧 `new List` / `new T[]` / `ToArray()`（用类字段复用或 Scratch 缓冲；仅在"确实有新增项"这种一次性分支里允许）。
   - **严禁**在热路径 `GetComponent`（在 `Awake` / `Attach` 里缓存引用）。
   - 例外要说清：`GameRoot.AttachPending` 里的 `ToArray()` 只在有待装配根时发生，属一次性分支。
2. **2D 物理与探针**：
   - 刚体（2D）按需冻结旋转：`Rigidbody2D.constraints` 含 `FreezeRotationZ`、`interpolation = Interpolate`（除非明确要它转）。
   - **重力只有一套**：逻辑层自算重力时，对应 `Rigidbody2D.gravityScale` 必须为 0，  
     否则逻辑重力与物理重力叠加，跳跃高度直接失控。
   - 探针只用 `Physics2D` 的 `NonAlloc` 重载（`Collider2D.Cast` / `Physics2D.OverlapCollider` 等传调用方给的缓冲）：  
     命中缓冲由调用方给，扫完逐条比 `distance` 取最近（不排序、不分配），不许调返回数组的 `OverlapAll` / 非 `NonAlloc` 版本。
   - 过滤用 `LayerMask`，**不许**每帧比较 `tag` 字符串。
   - 改碰撞体尺寸（`size` / `radius`）等于让物理重算接触，**差值视为没变就别写**，白改会引入小扰动。
3. **表现不碰逻辑**：颜色 / 缩放 / 调试绘制只在 `Presentation` 层做；  
   不许让 `Logic` 直接改 `Renderer`、`Material` 或场景对象。

---


## 7. 注释纪律 (Comment Discipline)

> 完整口径：`Docs/工程/注释规范.md`（本节的展开细则：预算数值、命令、反例对照；冲突时**以本节为准**）。  
> 机器判据已落地：`pwsh Tools/comment-lint.ps1`（退出码 0 = 通过；`-Mode report / tags / verify / seal`）。  
> 基线在 `Tools/comment-budget.json`，**只许由 `-Mode seal` 改写**，不许手调数字。

注释是本工程唯一**没有编译期兜底**的产物——写多了不会编译失败、没有测试会变红。  
因此**注释量受预算约束**，不是"随手补点说明"的自由区。

1. **唯一判据**（每次想写注释先问这一句）：  
   这条注释是不是在防止某个人做出一个「**编译门不拦、没有测试会红、只表现为手感 / 观感 / 性能错**」的改动？  
   是 → 写，且压成**一行**；否 → **不写**。
2. **只写这 9 类**：跨层时序约定 / 配表与 SO 字段映射 / 单位与量纲 / 魔法值来源 / 非直觉算法依据 /  
   接口契约（null 与 false 的语义）/ 已知坑与硬约束 / 静默失败 / 性能约束。
3. **禁止这 4 类**：`复述命名`（命名已说清的事）、`背景论证`（变更史、"曾经…"、"实测…"、未采纳方案、2D 版／3D 版对照句）、  
   `排版标签`、`冗余修饰`。进度叙事（`TODO` / 待办）不许进代码。
4. **XML 标签白名单只有 `<summary>` 和 `<remarks>`**：`<c>` `<para>` `<b>` `<i>` `<em>` `<strong>`  
   `<paramref>` `<param>` `<returns>` `<list>` `<item>` `<code>` `<br>` `<p>` `<see cref>` `<inheritdoc>`  
   一律物理删除、只留其中文字；`<see cref="X"/>` 降级为纯文本 `X`。**`<summary>` / `<remarks>`  
   允许在同一连续注释块内跨行开闭**（块内必须配平），其余注释仍一律单行。
5. **预算只降不升**：动过的文件，注释字符数不得超过改动前（新增文件的额度 = `max(8.0 × 代码行, 250)`，  
   约合 5 条文档注释，见规范 §5.2）。确需突破必须按规范 §5.4 写进 `budgetRaises` 并在交付说明里写明理由，  
   不许"顺手把红线改成合法"。
6. **改注释 == 改代码**：同样要过编译门。清理注释时不许顺手改代码 token、缩进、  
   字符串字面量（`[Tooltip("…")]` / `[Header("…")]` 里的中文**是代码**）、行尾风格或 BOM。
7. **当前基线**：2026-12-24 重封（`comment-budget.json`：`sealedAt: 00ff082`），23 个手写文件、3,164 注释字符。  
   动过的文件注释字符数不得超上表登记值；新文件走默认上限 `max(8.0 × 代码行, 250)`。数字口径见规范 §5.2。  
   `tagAllow` 为**空表**——任何白名单外标签都是直接 FAIL，没有"不新增即可"的缓冲。  
   `[Tooltip]` / `[Header]` 的规矩单独一套（规范 §4.8：写单位与边界、不复述字段名），且不计入注释预算。

---

## 8. Agent 执行改动工作流 (DoD Checklist)

当你接受任务并准备交付代码时，必须按顺序自检：

- [ ] 1\. 物理目录与命名空间严格对齐（`Assets/Scripts/**` ↔ `Unfinished.**`），且文件落在对应的 asmdef 目录里。
- [ ] 2\. 没有越层引用：`Foundation` / `Data` / `Logic` 里搜不到 `Unfinished.Presentation`；  
  也没有为了编过而给 asmdef 加反向 `references`。
- [ ] 3\. **没有手写 / 手改 / 删除任何 `.meta`**（新文件交给 Unity 生成）；没有碰 `Docs/策划案/**`（只读）。
- [ ] 4\. 没有触碰任何生成物禁区（`Library/`、`Temp/`、`obj/`、`*.csproj`、`Generated/`）；**没有创建任何备份文件**（`.bak*` / `*_backup_*`，回退靠 git，见 §3）。
- [ ] 5\. 热路径无堆内存分配（0 GC），没有新增 `Update` / `FixedUpdate`。
- [ ] 6\. `pwsh Tools/comment-lint.ps1` → `LINT OK`（预算不超、无新增白名单外标签）；改了注释再加  
  `-Mode verify -Base <上一个已验收提交>` → `VERIFY PASS`。
- [ ] 7\. `pwsh Tools/compile-gate.ps1` → `GATE OK`（6 个程序集 0 error、警告不超基线、无新增越层 / 游离文件 / 驱动违规）。  
  裸 `dotnet build` 只能算等价下限：它不按 asmdef 重扫文件表，新文件可能被漏编。
- [ ] 8\. 若写了测试：按 §9 放在 `Assets/Tests/Runtime/Editor/`、**中文 + `Test`** 命名；  
  写完后**没有自己跑测试、没有动编辑器进程**。
- [ ] 9\. 新增静态事件订阅必须成对：`EventCenter` 的 `+=` / `-=` 在同一生命周期内配对，  
  订阅方提供幂等退订入口并由表现层 `OnDisable` 调用，不留跨场景委托；  
  新增或改名的事件（`EventBus` 接入后）符合 §10：请求以 `Request` 开头，事实是过去式，无残留旧名。
- [ ] 10\. 没有新增 / 恢复任何"建 / 改 / 删场景物体或预制体"的 Editor 脚本；需要动场景时，
      已在对话里给出可照点的操作清单（§3「场景归你，AI 不写装配脚本」）。

---


## 9. 测试规范 (Test Discipline)

本工程**当前没有任何测试**（`com.unity.test-framework` 已装，`Assets/Tests/` 尚未建立）。  
一旦要写，规则如下，不许自创一套：

- **只走 Unity 的测试模式**：用 Unity Test Framework（NUnit）写 EditMode 测试，由人在编辑器的 Test Runner  
  （`Window ▸ General ▸ Test Runner ▸ EditMode`）里运行。  
  **严禁**自带 runner：不许 `dotnet test`、不许写 `Main`、不许装 xUnit / MSTest，也不许把测试塞进  
  `Assets/Scripts` 冒充运行时代码。
- **路径**：`Assets/Tests/Runtime/Editor/`。
- **命名**：文件名 = 类名 = **中文 + `Test`**，例如 `移动账本Test.cs`。不写英文前缀、不用英文 `*Tests` 复数形式。
  - 命名空间统一 `Unfinished.Tests`，类用 `public sealed class`。
  - `[Test]` 方法名也用中文，`场景_期望` 用下划线断开（`松键_只走减速度_不改转向加速度`）。
  - 断言末尾带一句中文说明（`Assert.AreEqual(6f, speed, Eps, "水平速度 = moveSpeed")`）——  
    这是未来看红灯的人唯一的线索。
- **写完就停手，等用户跑**：
  - 交付时只说清「哪个文件、覆盖什么、期望什么」，然后**等用户在 Unity 里运行**并回报结果。
  - **严禁**结束 / 重启 / 关闭 Unity 进程：不许 `taskkill`、`Stop-Process`、`kill`、关窗口，  
    也不许为了「让它刷新」去动 `Library/` 或人为触发 domain reload。
  - 测试文件落到磁盘后编辑器自己会导入编译；**不要**替它生成 `.meta`（§3）。  
    若用例没出现在 Test Runner 里，**报告现象**，不要自己去改 asmdef 的 `references` 或工程设置。
- **红灯处置**：先判断是实现错了还是测试写错了。前者的修复只在 `Assets/Scripts`；  
  **严禁**为了让灯变绿去放宽断言、改用 `[Ignore]`、跳过用例或改基线数字。
- **门禁暂不覆盖测试**：`Assets/Tests/` 还不存在，`compile-gate.ps1` 当前编的是 `Assets/Scripts` 下那 6 个 asmdef；  
  `comment-lint.ps1` 只管 `Assets/Scripts/**`。将来建了测试程序集，门禁会按 asmdef 自动接管编译，  
  但注释预算仍要手动把新目录加进 `comment-lint.ps1` 的覆盖面。

---

## 10. 事件命名规范 (Event Naming)

本工程**目前还没有 `EventBus<T>`**：跨层通信走静态 `EventCenter`（`Logic/EventCenter.cs`，6 组事件）与  
`ISceneRoot` / 接口注入。现有 `EventCenter` 事件名暂保留，下面两条只许在引入 `EventBus<T>` 或改名事件时适用：

| 类别             | 语义                                 | 命名                           | 实例                                    |
| -------------- | ---------------------------------- | ---------------------------- | ------------------------------------- |
| **请求 Request** | 一方**要求**另一方干活，谁干、干不干由订阅者决定，发布者不等结果 | `Request` 开头 + **动词原形 + 对象** | `RequestCameraShake`、`RequestHitStop` |
| **事实 Fact**    | 某事**已经发生**，发布者只是陈述，订阅者自行反应         | **过去式**（`-ed` / 不规则过去式/过去分词） | `PlayerHealthChanged`、`WorldReversed` |

1. **只有这两类**。`XxxEvent`、`XxxNotification`、`OnXxx`、`XxxMessage` 这类"中性名"一律不许。
2. **请求不许用 `-ed` 收尾**（`HitStopRequested` 是事实语法却在要求别人干活），一律 `Request + 动词原形`。
3. **事实必须是过去式**：`PlayerHealthChanged` 对；`PlayerHealthChange` 错。名词不能当事实名。
4. **同一件事的请求与事实分开命名**，不许塞一个 bool 凑成一个事件。
5. **落点**：跨层共享的事件结构体只放 `Assets/Scripts/Logic/` 下的统一文件；表现层私有的调试事件可以就近定义，  
   命名照旧受本节约束。
6. **处理器**：订阅端方法以 `On` 开头并写清事件语义；`Subscribe` 与 `Unsubscribe` 必须成对——静态总线不会自己忘掉旧实例。
7. **改名 = 改代码**：改事件名要同步 grep 全仓（订阅点、处理器、日志、`Docs/**/*.md` 的引用），过 `compile-gate.ps1`；  
   `Docs/策划案/**` 里即使写着旧名**也不许改**（§3）。

---

## 11. 工程速查

路径索引已独立成 **`Docs/工程/工程速查.md`**（按「宪章 / 程序集 / 驱动 / 表现层 / 场景 / 门禁」分组）。
本章只留三条口径，别的不重复：

1. **那张表只是导航，不立规矩**：它与本文件或 `Docs/工程/注释规范.md` 冲突时，**以本文件为准**。
2. **贴进去的路径必须真实存在**：增删改关键文件后同步那张表，过期项就地改掉——它过期了就会把人带错地方，
   而门禁查不出文档说谎。
3. **找文件先看表**，别靠猜目录；表里没有的东西，按 §2 的分层去找，找不到就补一行。
