# 共享架构总览

## 目标

Unity 与 OpenGL 是同一款游戏的两种表现实现，不是两个无关项目。架构目标是：

- **逻辑唯一性**：同一游戏规则只在 `LogicCore` 实现一次。
- **表现独立性**：Unity 与 OpenGL 各自实现渲染、输入、场景管理，互不依赖对方代码。
- **数据契约统一**：共享数据结构由 `LogicCore` 定义，表现层负责适配。
- **实现可替换性**：切换表现层不改变核心规则，且 `LogicCore` 可脱离两个引擎独立测试。

## 目录结构

```text
AnUnfinishedScene/            # Git 仓库根（origin/main 仍为单 Unity 项目）
├── LogicCore/                # 共享逻辑层（netstandard2.1 → LogicCore.dll）
│   ├── LogicCore.csproj
│   ├── Actor/                # 玩家规则与物理/显隐接口
│   ├── CameraMotion/         # 相机运动规则
│   ├── CreatShadow/          # 影子生成与投影数学
│   ├── Data/                 # 纯 C# 配置与数据表
│   ├── Game/                 # 游戏状态管理
│   ├── Input/                # 输入快照
│   ├── MovableCaster/        # 可移动皮影规则
│   └── UI/                   # 对话与 UI 逻辑
├── UnityProject/             # Unity 表现层（Unity 6 / 6000.3.24f1）
│   ├── Assets/Scripts/Presentation/   # 渲染、输入、场景、UI 适配
│   ├── Assets/Scripts/Data/           # 仅保留 ScriptableObject 配置壳
│   ├── Assets/Plugins/LogicCore.dll   # 共享逻辑程序集（入库）
│   └── ProjectSettings/ 等
├── OpenGLProject/            # OpenGL 表现层（net8.0 + Silk.NET）
│   └── Graphics_Game/Graphics_Game.csproj  # ProjectReference → LogicCore
└── docs/
    ├── Architecture.md       # 本文档
    ├── LogicCore.md          # 逻辑层开发指南
    ├── DataContract.md       # 共享数据契约
    ├── unity/                # Unity 侧历史文档
    └── opengl/               # OpenGL 侧历史文档
```

## 依赖方向

```text
            ┌──────────────┐
            │  LogicCore   │  纯 C#，netstandard2.1
            │  (DLL)       │  不引用 UnityEngine / Silk.NET
            └──────┬───────┘
                   │ 单向依赖
        ┌──────────┴──────────┐
        ▼                     ▼
┌───────────────────┐  ┌─────────────────────┐
│ UnityProject      │  │ OpenGLProject       │
│ Assets/Plugins/   │  │ ProjectReference    │
│ LogicCore.dll     │  │ → LogicCore.csproj  │
└───────────────────┘  └─────────────────────┘
```

- **Unity 侧接入方式（方案 A）**：`LogicCore` 编译为 `netstandard2.1` 程序集，输出到 `UnityProject/Assets/Plugins/LogicCore.dll`。该目录下的 DLL 未绑定 asmdef，由 Unity 自动引用；`Unfinished.Presentation.asmdef` 等保留 `overrideReferences: false`，因此无需逐条列出预编译引用。
- **OpenGL 侧接入方式**：`Graphics_Game.csproj` 通过 `<ProjectReference Include="..\..\LogicCore\LogicCore.csproj" />` 直接引用项目，构建时自动编译 LogicCore。
- **禁止反向依赖**：`LogicCore` 不得引用任何表现层类型、UnityEngine、Silk.NET 或 OpenGL API。

## 运行数据流

```text
Unity InputSystem / Silk.NET 输入
        │  适配为
        ▼
InputSnapshot（纯数据，含 Move / JumpPressed / PointerPosition 等）
        │
        ▼
LogicCore 各 Logic 类（PlayerLogic / CameraLogic / ShadowLogic / ...）
        │  读取 PlayerInputContext、Data 表、GameState
        │  输出 PlayerOutput / CasterMove / ShadowProjectionOutput 等
        ▼
表现层接口实现（IMoveMotor / IPlayerView / IShadowView / IUIView / IMovableCasterView）
        │
        ▼
Unity Transform / Rigidbody / UI  或  OpenGL 模型矩阵 / 渲染管线
```

以角色移动为例：LogicCore 根据 `InputSnapshot` 和 `PlayerConfig` 计算本帧速度与朝向，通过 `IMoveMotor.SetVelocity` 下达指令；Unity 的 `MoveMotor` 把它写到 Rigidbody，OpenGL 侧把它转换为位移与模型矩阵。两者规则一致，呈现方式完全独立。

## 分支策略与协作边界

当前远端 `origin/main` 有同伴协作，因此 **`main` 保持原始单 Unity 项目结构，本次重构不合并进 `main`**。

| 分支 | 结构 | 用途 |
|---|---|---|
| `main`（= `origin/main`） | 根目录 `Assets/`、`Packages/`、`ProjectSettings/` | 同伴协作的单 Unity 项目，保持不动 |
| `FY/refactor` | `LogicCore/`、`UnityProject/`、`OpenGLProject/`、`docs/` | 共享架构重构分支，日常在此开发 |
| `master`、`temp` | OpenGL 历史提交树 | 从原 Graphics_Game 仓库迁入的归档分支，保留完整提交图 |
| `opengl-stash-archive` | OpenGL stash 对象 | 从原 Graphics_Game 仓库迁入的 stash 归档 |

规则：
1. 不把 `FY/refactor` 合并进 `main`，除非团队统一约定迁移并通知所有人重新添加 `UnityProject` 目录为 Unity 项目根。
2. 同伴在 `main` 上新增的逻辑改动，需定期 `git merge main` 到 `FY/refactor`，再同步到 `LogicCore` 并重新生成 DLL。
3. **切换分支前必须先关闭 Unity 编辑器**：Unity 打开 `UnityProject/` 时切到 `main`，会锁住 `UnityProject/Library/` 等生成物，且 `main` 的旧 `.gitignore` 只忽略根目录生成物，导致数千个未跟踪残留文件。
4. 从 `main` 切回 `FY/refactor` 后，Unity Hub 需打开 `D:/UnityProjects/AnUnfinishedScene/UnityProject`；若误开仓库根目录，Unity 会生成空项目。

## 开发、编译与提交流程

1. **编辑 LogicCore**：用 Visual Studio 打开 `LogicCore/LogicCore.csproj`（不要打开 `UnityProject/AnUnfinishedScene.sln`，它不含 LogicCore）。
2. **编译**：
   ```bash
   dotnet build D:/UnityProjects/AnUnfinishedScene/LogicCore/LogicCore.csproj -c Release
   ```
   或在 VS 中选 `Release` 后按 `F7`。`OutputPath` 已指向 `../UnityProject/Assets/Plugins/`，编译即更新 DLL，无需手动复制。
3. **验证 OpenGL 侧**：
   ```bash
   dotnet build D:/UnityProjects/AnUnfinishedScene/OpenGLProject/Graphics_Game.sln -c Release
   ```
4. **Unity 侧生效**：重新加载或重开 Unity，让 `Assets/Plugins/LogicCore.dll` 被重新导入。
5. **提交**：同时提交 `LogicCore/**/*.cs` 与更新后的 `UnityProject/Assets/Plugins/LogicCore.dll`（方案 A 约定 DLL 入库）。若 Unity 重新生成了 `LogicCore.dll.meta`，一并提交以保持 GUID 稳定。

## 长期维护原则

| 原则 | 含义 |
|---|---|
| 逻辑唯一性 | 同一游戏规则只在 LogicCore 实现一次，不在表现层复写 |
| 表现独立性 | Unity / OpenGL 不直接依赖对方代码，只通过接口与纯数据交互 |
| 数据契约统一 | 共享配置与数据结构由 LogicCore 定义，详见 `DataContract.md` |
| 测试独立性 | LogicCore 不依赖引擎，可单独建立单元测试工程验证规则 |
| 实现可替换性 | 新增第三种表现层时，只需实现 LogicCore 定义的接口 |
