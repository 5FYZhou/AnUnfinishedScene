# Dependency_Analysis — 类关系、调用关系、数据流与模块依赖

> **已封印（2026-12-23）**：本文为当日现状快照，内容不再修改。

> 事实依据：24 个 `.cs` 源码逐行核查 + `.unity`/`.prefab`/`.asset` 中的 GUID 引用核查。
> 本文只描述"现状是什么"；问题定性见 `Design_Review.md`，改动顺序见 `Refactoring_Plan.md`。

---

## 1. 继承与接口实现关系

### 1.1 继承

| 派生类 | 基类 | 位置 |
| --- | --- | --- |
| `Singleton<T>` | `MonoBehaviour` | `Foundation/Singleton.cs:7` |
| `GameRoot` | `Singleton<GameRoot>` | `Presentation/Root/GameRoot.cs:12` |
| 其余 12 个 MonoBehaviour | `MonoBehaviour`（直接） | 见 `Project_Overview.md` |
| `MatSprite_SO`、`CastSpawn_SO`、`Dialogue_SO` | `ScriptableObject` | `Data/*.cs:10` |
| `TagSelectorAttribute` | `PropertyAttribute` | `Data/MatSprite_SO.cs:29` |
| `TagSelectorDrawer` | `PropertyDrawer` | `Editor/TagSelectorDrawer.cs:10` |
| `@InputSys` | 实现 `IInputActionCollection2, IDisposable` | `Generated/InputSys.cs:77`（自动生成，未使用） |

### 1.2 接口实现（项目自定义接口）

| 接口 | 实现者 | 说明 |
| --- | --- | --- |
| `ISceneRoot` | `DialogueUI`、`playerMove`、`MoveController`、`CameraController` | 各有 `Order` 与幂等 `Attach()`；`OnEnable`/`OnDisable` 自行向 `GameRoot` 注册/注销 |
| `IRenderTicked` | `DialogueUI`、`MoveController`、`CameraController` | 由 `GameRoot.Update` 以 `Time.unscaledDeltaTime` 和 `RenderSnapshot` 驱动 |
| `IPhysicsTicked` | `playerMove` | 由 `GameRoot.FixedUpdate` 以 `Time.fixedDeltaTime` 和 `Snapshot` 驱动 |

> 4 个 `ISceneRoot` 的 `Attach()` 均为空实现（`DialogueUI.cs:39-67` 是唯一有实际逻辑的 `Attach`，其余三个为空方法体），实际初始化仍散落在各自的 `Start()` / `Awake()` 中。

---

## 2. 整体类关系图（Mermaid）

```mermaid
classDiagram
    direction TB

    class Singleton~T~ {
        <<MonoBehaviour>>
        +static T Instance
        #virtual void Awake()
    }
    class GameRoot {
        <<ISceneRoot 持有者>>
        -List~ISceneRoot~ _sceneRoots
        -List~ISceneRoot~ _pendingAttach
        -SceneTransition _sceneTransition
        -InputProvider _inputProvider
        +bool RequestNextLevel()
        +void RegisterSceneRoot(ISceneRoot)
        +void UnregisterSceneRoot(ISceneRoot)
        -void Update()
        -void FixedUpdate()
    }
    GameRoot --|> Singleton~T~

    class ISceneRoot {
        <<interface>>
        +int Order
        +void Attach()
    }
    class IRenderTicked {
        <<interface>>
        +void RenderTick(float, in InputSnapshot)
    }
    class IPhysicsTicked {
        <<interface>>
        +void FixedTick(float, in InputSnapshot)
    }

    class DialogueUI {
        +int Order
        +void Attach()
        +void RenderTick()
    }
    class playerMove {
        +int Order
        +void FixedTick()
        +void TryEnterDoor()
    }
    class MoveController {
        +int Order
        +void RenderTick()
    }
    class CameraController {
        +int Order
        +void RenderTick()
        -IEnumerator FlyIntoScreen()
        -IEnumerator FlyBack()
    }

    DialogueUI ..|> ISceneRoot
    DialogueUI ..|> IRenderTicked
    playerMove ..|> ISceneRoot
    playerMove ..|> IPhysicsTicked
    MoveController ..|> ISceneRoot
    MoveController ..|> IRenderTicked
    CameraController ..|> ISceneRoot
    CameraController ..|> IRenderTicked

    GameRoot o-- ISceneRoot : 注册表
    GameRoot --> IRenderTicked : Update 分发
    GameRoot --> IPhysicsTicked : FixedUpdate 分发
    GameRoot *-- InputProvider : 持有/Dispose
    GameRoot *-- SceneTransition : 持有

    class InputProvider {
        -bool _enabled
        -InputSnapshot _render
        -InputSnapshot _step
        +void Tick()
        +void BeginStep()
        +void EndStep()
    }
    class InputSnapshot {
        <<readonly struct>>
        +Vector2 Move
        +bool JumpPressed
        +bool TabPressed
        +bool PointerPressed
        +bool SubmitPressed
    }
    InputProvider ..> InputSnapshot : 构造
    IRenderTicked ..> InputSnapshot : in 参数
    IPhysicsTicked ..> InputSnapshot : in 参数

    class EventCenter {
        <<static>>
        +event ChangeCamera
        +event GetKey
        +event TouchDoor
        +event SpawnCastByIndex
        +event InputEnabledChanged
        +event DialogueFinished
    }
    InputProvider ..> EventCenter : 订阅 InputEnabledChanged
    DialogueUI ..> EventCenter : 发布 InputEnabledChanged / DialogueFinished
    playerMove ..> EventCenter : 发布 InputEnabledChanged
    CameraController ..> EventCenter : 发布 ChangeCamera
    CreatShadow ..> EventCenter : 订阅 ChangeCamera
    SpawnMenuControl ..> EventCenter : 订阅 ChangeCamera / DialogueFinished
    CastIconButton ..> EventCenter : 发布 SpawnCastByIndex
    CastIconList ..> EventCenter : 订阅 SpawnCastByIndex (空)
    CastSpawner ..> EventCenter : 订阅 SpawnCastByIndex

    class SceneTransition {
        -TransitionMask _mask
        +bool RequestNextLevel()
        +bool LoadLevel(int)
    }
    class TransitionMask {
        -Image _image
        +IEnumerator CoFadeIn()
        +IEnumerator CoFadeOut()
    }
    SceneTransition *-- TransitionMask : CreatePersistent
    SceneTransition ..> SceneName : 解析关卡 id
    playerMove ..> GameRoot : RequestNextLevel

    class Movable {
        +float maxUp/maxDown/maxLeft/maxRight/maxForward/maxBackward
        +Color highlightColor
        +bool MOVABLE
        +Vector3 InitPos
        +void Highlight()
        +void ClearHighlight()
    }
    MoveController --> Movable : 拾取/高亮/读写边界
    CastSpawner --> Movable : 生成时配置边界与 InitPos

    class CreatShadow {
        +MatSprite_SO database
        +GameObject playerPre
        -Dictionary~GameObject,GameObject~ shadows
        -void Generate()
        -void SpawnPlayer()
    }
    class MatSprite_SO {
        +List~MaterialSpritePair~ pairs
    }
    CreatShadow --> MatSprite_SO : 名称匹配
    CreatShadow ..> playerMove : 运行时 Instantiate(rooster.prefab)

    class CastIconList {
        +CastSpawn_SO config
        +void Rebuild()
    }
    class CastIconButton {
        +bool nameIsIndex
        +bool hideOnClick
        +void OnClicked()
    }
    class CastSpawner {
        +CastSpawn_SO config
        +Transform spawnParent
    }
    class CastSpawn_SO {
        +List~CastSpawnPair~ casts
    }
    class Dialogue_SO {
        +List~string~ sentences
    }
    CastIconList --> CastSpawn_SO : 生成图标
    CastIconList ..> CastIconButton : 配置参数
    CastSpawner --> CastSpawn_SO : 生成皮影
    DialogueUI --> Dialogue_SO : 播放文本
    SpawnMenuControl ..> DialogueUI : FindFirstObjectByType

    class TagSelectorAttribute {
        <<PropertyAttribute>>
    }
    class TagSelectorDrawer {
        <<PropertyDrawer>>
        +void OnGUI()
    }
    MatSprite_SO ..> TagSelectorAttribute : 标注 tag 字段
    TagSelectorDrawer ..> TagSelectorAttribute : CustomPropertyDrawer

    class InputSys {
        <<auto-generated 未使用>>
    }
```

### 2.1 直接对象引用（含 Inspector 注入与运行时查找）

| 引用方 | 被引用对象 | 获取方式 | 代码位置 |
| --- | --- | --- | --- |
| `GameRoot` | `InputProvider`、`SceneTransition` | 运行时 `new` / 静态工厂 | `GameRoot.cs:31-33` |
| `SceneTransition` | `TransitionMask` | 运行时 `CreatePersistent()` | `SceneTransition.cs:22` |
| `CameraController` | `mainCam`, `screenCam`, `screenRT`, `screenViewPoint`, `flyCurve` | Inspector 序列化引用 | `CameraController.cs:18-26`；场景 `[Main Camera]` |
| `MoveController` | `mainCam` | Inspector + `Camera.main` 懒回退 | `MoveController.cs:20,31`；场景 `[MoveController]` |
| `MoveController` | `Movable` | `hit.transform.GetComponentInParent<Movable>()`（点击时） | `MoveController.cs:54` |
| `Movable` | `Renderer` + 子 Renderer | `Awake` 中 `GetComponent` / `GetComponentsInChildren` | `Movable.cs:30,66` |
| `CreatShadow` | `database`, `curtain`, `parent`, `spotLight`, `curtainLayer`, `playerPre`, `birthPoint` | Inspector 序列化引用 | `CreatShadow.cs:10-37`；场景 `[CreatShadow]` |
| `CreatShadow` | 影子映射 `Dictionary<GameObject, GameObject>` | 运行时 `Generate()` 填充 | `CreatShadow.cs:40,165` |
| `CreatShadow` | 场景全部 `Renderer` | `FindObjectsByType<Renderer>` | `CreatShadow.cs:98,280` |
| `CastIconList` | `config`, `iconPrefab` | Inspector | 场景 `[Content]` |
| `CastSpawner` | `config`, `spawnParent` | Inspector | 场景 `[CastSpawner]` |
| `CastSpawner` | 新生成实例的 `Movable` | `cast.GetComponent<Movable>()` | `CastSpawner.cs:57` |
| `DialogueUI` | `dialogue`, `textComponent`, `dialogueRoot` | Inspector + 反射探测 `text` 属性 | `DialogueUI.cs:17-23,141-156` |
| `SpawnMenuControl` | `spawnMenu`, `mainCamera` | Inspector + `FindFirstObjectByType<DialogueUI>` | `SpawnMenuControl.cs:14,17,38` |
| `playerMove` | `Rigidbody2D`, `Animator` | `Start` 中 `GetComponent` | `playerMove.cs:73-74` |
| `playerMove` | 幕前相机 | `FindObjectsByType<Camera>` 后按名字 `"screenCamera"` 匹配 | `playerMove.cs:63-71` |
| `playerMove` | `GameRoot` | `GameRoot.Instance` 静态单例 | `playerMove.cs:50` |
| 4 个 `ISceneRoot` | `GameRoot` | `GameRoot.Instance` 静态单例 | 各自 `OnEnable`/`OnDisable` |

---

## 3. 方法调用关系（跨脚本）

| 调用方 → 被调方 | 具体方法/成员 | 位置 | 传递方式 |
| --- | --- | --- | --- |
| `GameRoot` → `InputProvider` | `Init()`, `Tick()`, `BeginStep()`, `EndStep()`, `Dispose()`, `RenderSnapshot`, `Snapshot` | `GameRoot.cs:32,45,71-72,89-99` | 直接对象调用 + 属性 |
| `GameRoot` → `ISceneRoot` / `IRenderTicked` / `IPhysicsTicked` | `Attach()`, `RenderTick()`, `FixedTick()` | `GameRoot.cs:78,96,117` | 接口调用，`in InputSnapshot` |
| `GameRoot` → `SceneTransition` | `CreatePersistent()`, `RequestNextLevel()` | `GameRoot.cs:33,38` | 静态工厂 / 直接对象 |
| `SceneTransition` → `SceneName` | `TryGetLevelId()`, `GetLevelName()` | `SceneTransition.cs:33,35,53` | 静态工具调用 |
| `SceneTransition` → `TransitionMask` | `CoFadeIn()`, `CoFadeOut()` | `SceneTransition.cs:67,85,93` | 协程嵌套 `yield return` |
| `playerMove` → `GameRoot` | `RequestNextLevel()` | `playerMove.cs:50` | 单例属性 |
| `DialogueUI` → `Dialogue_SO` | `sentences` | `DialogueUI.cs:59-60,98-99,111,122` | SO 字段读取 |
| `DialogueUI` → `EventCenter` | `CallInputEnabledChanged(false/true)`, `CallDialogueFinished()` | `DialogueUI.cs:57,130,131` | 静态事件 |
| `playerMove` → `EventCenter` | `CallInputEnabledChanged(false)` | `playerMove.cs:52` | 静态事件 |
| `InputProvider` → `EventCenter` | 订阅 `InputEnabledChanged` | `InputProvider.cs:19,24` | 静态事件 |
| `CameraController` → `EventCenter` | `CallChangeCamera(inScreenView)` | `CameraController.cs:87,122` | 静态事件 |
| `CreatShadow` → `EventCenter` | 订阅 `ChangeCamera`（`OnChangeCamera`） | `CreatShadow.cs:46,51` | 静态事件 |
| `SpawnMenuControl` → `EventCenter` | 订阅 `ChangeCamera`, `DialogueFinished` | `SpawnMenuControl.cs:21-28` | 静态事件 |
| `CastIconButton` → `EventCenter` | `CallSpawnCastByIndex(index)` | `CastIconButton.cs:31` | 静态事件 |
| `CastIconList` → `EventCenter` | 订阅 `SpawnCastByIndex`（空 `OnSpawned`） | `CastIconList.cs:79,84,89` | 静态事件 |
| `CastSpawner` → `EventCenter` | 订阅 `SpawnCastByIndex`（`OnSpawnRequested`） | `CastSpawner.cs:21,26` | 静态事件 |
| `CastIconList` → `CastIconButton` | 写 `nameIsIndex`, `hideOnClick` | `CastIconList.cs:58-63` | 组件字段写入 |
| `CastSpawner` → `Movable` | 写 `maxLeft/Right/Up/Down/Forward/Backward`, `MOVABLE`, `InitPos` | `CastSpawner.cs:57-69` | 组件字段写入 |
| `MoveController` → `Movable` | `Highlight()`, `ClearHighlight()`, 读 `InitPos` 与各边界、`MOVABLE` | `MoveController.cs:46-47,59,64-73` | 方法调用 + 字段读取 |
| `CreatShadow` → `playerMove` | `Instantiate(playerPre, ...)`（间接，挂有 `playerMove`） | `CreatShadow.cs:77` | 预制体实例化 |
| `SpawnMenuControl` → `DialogueUI` | `FindFirstObjectByType<DialogueUI>` | `SpawnMenuControl.cs:38` | Unity 类型查找 |
| `CastIcon.prefab` → `CastIconButton` | `Button.onClick` → `OnClicked` | `CastIcon.prefab:124-126` | UnityEvent 序列化绑定 |
| Unity Editor → `TagSelectorDrawer` | `OnGUI` for `[TagSelector]` | `MatSprite_SO.cs:23`, `TagSelectorDrawer.cs:9,12` | 特性驱动 |

---

## 4. 事件订阅与发布关系矩阵

`EventCenter.cs` 共 6 组静态事件，实际使用如下（"发布"= `CallXxx`，"订阅" = `+=`）：

| 事件 | 发布者 | 订阅者 | 语义 |
| --- | --- | --- | --- |
| `ChangeCamera(bool isScreen)` | `CameraController.cs:87,122`（飞行结束） | `CreatShadow.cs:46`、`SpawnMenuControl.cs:21` | 相机视角切换完成的事实，同时被当作影子/公鸡生成与菜单隐藏的触发命令 |
| `GetKey(string keyName)` | 无 | 无 | 死事件 |
| `TouchDoor()` | 无 | 无 | 死事件 |
| `SpawnCastByIndex(int index)` | `CastIconButton.cs:31` | `CastIconList.cs:79`（空实现）、`CastSpawner.cs:21` | UI 图标点击 → 请求生成第 index 个皮影 |
| `InputEnabledChanged(bool enabled)` | `playerMove.cs:52`（false）、`DialogueUI.cs:57`（false）、`DialogueUI.cs:130`（true） | `InputProvider.cs:19` | 多方写入的全局输入开关 |
| `DialogueFinished()` | `DialogueUI.cs:131` | `SpawnMenuControl.cs:22` | 开场对话结束的事实 |

**订阅配对核查**：所有实际存在的订阅均在 `OnEnable`/`OnDisable` 成对 `+=`/`-=`（`CreatShadow:44-53`、`CastIconList:77-85`、`CastSpawner:19-27`、`SpawnMenuControl:19-29`、`InputProvider:17-26`）。但 `EventCenter` 是静态类，事件委托链不随场景卸载自动清空，依赖各组件 `OnDisable` 正确执行；若组件被 `Destroy` 而未触发 `OnDisable`（非常规路径）或使用 `enabled=false` 后未注销的组件，会产生悬挂引用。

---

## 5. 共享数据与状态依赖

| 共享状态 | 写入方 | 读取方 | 传递方式 / 风险点 |
| --- | --- | --- | --- |
| `GameRoot.Instance` | `Singleton<T>.Awake` / `Instance` getter | 4 个 `ISceneRoot` + `playerMove` | 全局静态；`Instance` getter 会隐式创建 GameRoot |
| `EventCenter.InputEnabledChanged` → `_enabled` | `DialogueUI`、`playerMove` | `InputProvider` | 多方写、单方读；无优先级/所有权；`DialogueUI.Finish()` 无条件写 true |
| `InputProvider._render` / `_step` | `InputProvider.Tick()` / `BeginStep()` | `GameRoot` → 各 `IRenderTicked`/`IPhysicsTicked` | 渲染帧与物理帧双快照；禁用输入时仍保留 `submitPressed` 供对话推进 |
| `EventCenter.ChangeCamera` → `inScreenView` | `CameraController` | `CreatShadow`、`SpawnMenuControl` | 隐式约定 `true` = 幕前视角；`SpawnMenuControl` 另存一份 `_inScreenView` 副本 |
| `Movable.InitPos` 与 6 个边界字段 | `Movable.Awake`（initPos）、`CastSpawner`（全部边界 + InitPos 覆写） | `MoveController.HandleMove` | 三个类共享可变字段，无封装/约束 |
| `Movable.MOVABLE` | `CastSpawner.cs:66` | `MoveController.cs:36,55` | 全局可变开关 |
| `CreatShadow.shadows` | `Generate()` / `Clear()` | `Clear()` | 私有字典，生命周期绑定 ChangeCamera 事件 |
| `playerMove.isGrounded` / `isjumping` / `jumpNow` / `movingR` / `movingL` / `faceR` | `playerMove` 内部 | `playerMove` 内部（`isGrounded` 为 public 但无外部读取） | 单一类内状态，但重置分散在 `Start`/`CheckGrounded`/`CheckOutOfScreen` |
| `CameraController.mainStartPos` / `mainStartRot` | `FlyIntoScreen` | `FlyBack` | 跨协程实例字段，依赖两个协程严格配对 |
| `DialogueUI` 私有状态（`_attached`/`_finished`/`_sentenceIndex`/`_visibleChars` 等） | `Attach`/`RenderTick`/`Advance` | 同左 | 单类内聚，状态较清晰 |
| `SpawnMenuControl._inDialogue` | `Start()`、`OnDialogueFinished()` | `Apply()` | 仅由 `DialogueFinished` 清除；初始靠类型查找推断 |
| 场景 SO 资产（9 个 `.asset`） | 用户在 Inspector 编辑 | `CreatShadow`/`CastIconList`/`CastSpawner`/`DialogueUI` | 只读消费；**场景引用存在错位**，见 §7 |

---

## 6. 模块依赖图与运行时数据流

### 6.1 程序集（模块）依赖图

```mermaid
flowchart LR
    subgraph Runtime["运行时程序集（6 个 asmdef 中的 5 个）"]
        PRES["Unfinished.Presentation<br/>15 个 .cs"]
        LOGIC["Unfinished.Logic<br/>3 个 .cs"]
        DATA["Unfinished.Data<br/>3 个 .cs"]
        FOUND["Unfinished.Foundation<br/>1 个 .cs"]
        GEN["Unfinished.Generated<br/>1 个 .cs（自动生成，未使用）"]
        INPUTSYS["Unity.InputSystem"]
    end
    subgraph Editor["Editor-only"]
        ED["Unfinished.Editor<br/>1 个 .cs"]
    end

    PRES --> LOGIC
    PRES --> DATA
    PRES --> FOUND
    PRES --> GEN
    PRES --> INPUTSYS
    LOGIC --> DATA
    LOGIC --> FOUND
    ED --> DATA
    GEN --> INPUTSYS

    classDef dead stroke-dasharray: 5 5
    class GEN dead
```

说明：所有箭头方向符合 `AGENTS.md` §2 的单向分层；`Generated` 与 `InputSystem` 被 Presentation 引用但手写代码**没有使用 `@InputSys` 类**，属于"编译期存在、运行期空转"的依赖。

### 6.2 运行时数据流（按帧与事件）

```mermaid
flowchart TB
    HW["Keyboard.current / Mouse.current"]
    IPC["InputProvider.Tick()<br/>_render 快照"]
    GR_U["GameRoot.Update<br/>unscaledDeltaTime"]
    GR_F["GameRoot.FixedUpdate<br/>fixedDeltaTime"]
    STEP["InputProvider.BeginStep()<br/>_step 快照"]

    HW --> IPC --> GR_U
    GR_U -->|"RenderTick(dt, in RenderSnapshot)"| CC["CameraController"]
    GR_U -->|"RenderTick"| MC["MoveController"]
    GR_U -->|"RenderTick"| DU["DialogueUI"]
    GR_U --> GR_F --> STEP
    STEP -->|"FixedTick(dt, in Snapshot)"| PM["playerMove"]

    subgraph Events["EventCenter 静态事件"]
        E1["ChangeCamera(bool)"]
        E2["InputEnabledChanged(bool)"]
        E3["SpawnCastByIndex(int)"]
        E4["DialogueFinished()"]
    end

    CC -->|"CallChangeCamera"| E1
    E1 --> CS["CreatShadow"]
    E1 --> SMC["SpawnMenuControl"]
    DU -->|"CallInputEnabledChanged"| E2
    PM -->|"CallInputEnabledChanged(false)"| E2
    E2 -->|"订阅"| IPC
    DU -->|"CallDialogueFinished"| E4
    E4 --> SMC
    ICB["CastIconButton"] -->|"CallSpawnCastByIndex"| E3
    E3 --> CIL["CastIconList（空处理）"]
    E3 --> CSP["CastSpawner"]

    subgraph Data["SO 配置资产"]
        D1["Dialogue_SO"]
        D2["CastSpawn_SO"]
        D3["MatSprite_SO"]
    end
    D1 --> DU
    D2 --> CIL
    D2 --> CSP
    D3 --> CS

    CSP -->|"Instantiate + 配置 Movable"| CAST["皮影实例 (Movable)"]
    MC -->|"拾取/高亮/Transform 写入"| CAST
    CS -->|"投影生成 2D 影子"| SHADOW["影子 GameObject<br/>SpriteRenderer + BoxCollider2D"]
    CS -->|"Instantiate(rooster.prefab)"| PM
    SHADOW -->|"Ground 层碰撞/射线"| PM
    PM -->|"RequestNextLevel()"| ST["SceneTransition → TransitionMask → LoadScene"]
```

### 6.3 关键时序（Tab 切幕前 → 幕前玩法 → 碰门换关）

```mermaid
sequenceDiagram
    participant GR as GameRoot
    participant IP as InputProvider
    participant CC as CameraController
    participant EC as EventCenter
    participant CS as CreatShadow
    participant SMC as SpawnMenuControl
    participant PM as playerMove
    participant ST as SceneTransition

    GR->>IP: Update: Tick()
    GR->>CC: RenderTick(unscaledDt, in RenderSnapshot)
    alt TabPressed 且 !isSwitching
        CC->>CC: StartCoroutine(FlyIntoScreen) [Time.deltaTime]
        CC->>EC: CallChangeCamera(true)
        EC->>CS: OnChangeCamera(true)
        CS->>CS: Generate() [FindObjectsByType<Renderer> + 投影]
        CS->>PM: SpawnPlayer() [Instantiate rooster.prefab]
        EC->>SMC: OnChangeCamera(true) → 隐藏菜单
    end
    GR->>IP: FixedUpdate: BeginStep()
    GR->>PM: FixedTick(fixedDt, in Snapshot)
    PM->>PM: CheckGrounded → CheckInput → HandleFlip → HandleVelocity → CheckOutOfScreen
    PM->>GR: 碰到 Door: RequestNextLevel()
    GR->>ST: RequestNextLevel()
    ST->>ST: CoTransition: Mask.CoFadeIn → LoadScene(Level_n+1) → CoFadeOut
    PM->>EC: CallInputEnabledChanged(false)
    EC->>IP: OnInputEnabledChanged(false) → Clear()
```

---

## 7. 场景与预制体的实际挂载/引用（GUID 核查）

下表由 `.unity` / `.prefab` 中 `m_Script.guid` 与 `.cs.meta` 的 `guid` 对照得出，反映真实运行配置：

| 场景 / 预制体 | 挂载的项目脚本 | 关键序列化字段事实 |
| --- | --- | --- |
| `Level_1.unity` | `CameraController`, `CreatShadow`, `MoveController`, `CastIconList`, `CastSpawner`, `DialogueUI`, `SpawnMenuControl` | `CastIconList.config` = `CastSpawn_SO_L1`；`CastSpawner.config` = `CastSpawn_SO_L1`；`DialogueUI.dialogue` = `Dialogue_SO_1`；`CreatShadow.enableShadowAlpha` = 0；`playerPre` = `prefabs/rooster.prefab`；`curtainLayer.m_Bits` = 64 |
| `Level_2.unity` | 同上 7 个 | `CastIconList.config` = **`CastSpawn_SO_L1`**；`CastSpawner.config` = **`CastSpawn_SO_L2`**；`DialogueUI.dialogue` = **null (`fileID: 0`)**；`CreatShadow.database` = `MaterialSprite_SO_L2` |
| `Level_3.unity` | 同上 7 个 | `CastIconList.config` = **`CastSpawn_SO_L1`**；`CastSpawner.config` = **`CastSpawn_SO_L3`**；`DialogueUI.dialogue` = **`Dialogue_SO_1`**；`CreatShadow.database` = `MaterialSprite_SO_L3` |
| `Assets/Resources/prefab/CastIcon.prefab` | `CastIconButton` | `Button.onClick` → `CastIconButton.OnClicked`（`CastIcon.prefab:124-126`） |
| `Assets/Resources/prefabs/rooster.prefab` | `playerMove` | `moveV=(1,0)`, `jumpV=(0,4)`, `rayDistance=0.1`, `rayOffset=(0,-0.35)`, `groundLayer.m_Bits=512` |
| 29 个 `Assets/Resources/prefabs/paper/**/*.prefab` | `Movable` | 三关分别 8 / 13 / 8 个纸片预制体，参数各不相同 |
| `Assets/Scenes/SampleScene.unity` | 无项目脚本 | 不在 Build Settings 中 |

**配置表条目实测数量**（与 §7 的错位直接相关）：

| SO 资产 | 条目数 | castName |
| --- | --- | --- |
| `CastSpawn_SO_L1.asset` | 2 | `Plank_Color`, `Stone_Color` |
| `CastSpawn_SO_L2.asset` | 3 | `L2_Plank`, `L2_Rack`, `L2_Vat` |
| `CastSpawn_SO_L3.asset` | 1 | `L3_Plank` |

由此产生一个**可由代码与序列化数据直接推导的确定性错位**：`CastIconList` 以自身 `config.casts` 的下标 `i` 命名图标并发送 `SpawnCastByIndex(i)`（`CastIconList.cs:50-54`、`CastIconButton.cs:25,31`），而 `CastSpawner` 以自身 `config.casts[index]` 取 prefab（`CastSpawner.cs:36-42`）。两者在 Level_2/3 指向不同 SO 时，图标与产物不一致，且 Level_3 索引 1 越界。详见 `Design_Review.md` 问题 **D-02**。

---

## 8. 循环依赖与耦合结论

- **程序集层**：无循环依赖，6 个 asmdef 的引用图为 DAG（见 §6.1）。
- **类层**：无静态方法互相递归调用的循环；但存在**双向耦合链**：
  - `GameRoot → (接口) ISceneRoot → playerMove → GameRoot.Instance`（通过注册表 inversion 解除了编译期依赖，运行期仍双向交互）；
  - `SpawnMenuControl → DialogueUI`（类型查找）+ `DialogueUI → EventCenter.DialogueFinished → SpawnMenuControl`（事件回环，但方向清晰）；
  - `EventCenter.ChangeCamera` 使 `CameraController` 间接驱动 `CreatShadow` 与 `SpawnMenuControl`，名义上解耦、实质上由共享布尔语义 `isScreen` 耦合。
- **跨模块访问密度**：`EventCenter` 是最大枢纽（6 个事件 / 9 个脚本）；`GameRoot` 是第二枢纽（4 个场景根 + 输入 + 转场）。这是"单一驱动 + 静态事件总线"结构的必然结果，当前规模下可控，但事件语义混杂与多方写全局状态是主要耦合风险（见 `Design_Review.md`）。
