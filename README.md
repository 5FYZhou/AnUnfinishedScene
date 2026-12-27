# AnUnfinishedScene

同一款 2D 皮影游戏的双表现层工程：Unity 与 OpenGL 共享一份纯 C# 逻辑核心 `LogicCore`，各自独立实现渲染、输入与表现。

## 分支说明

| 分支 | 结构 | 用途 |
|---|---|---|
| `main`（= `origin/main`） | 根目录 `Assets/`、`Packages/`、`ProjectSettings/` | 原始单 Unity 项目，团队协作用，保持不动 |
| `Graphics` | `LogicCore/`、`UnityProject/`、`OpenGLProject/`、`docs/` | 共享架构主分支：逻辑核心 + Unity / OpenGL 双表现层 |
| `FY/refactor` | 根目录 `Assets/`、`Packages/`、`ProjectSettings/` | Unity 侧逻辑分层重构历史，停在 `3410908` |

`Graphics` 与 `main` 是两条独立演进的分支：不要直接把 `Graphics` 合并进 `main`，否则 `main` 的 Unity 项目根目录会变化；若团队决定统一切换架构，需约好时间并通知所有人重新用 Unity Hub 添加 `UnityProject` 目录。

## 目录结构（Graphics 分支）

```text
.
├── LogicCore/                # 共享逻辑层，netstandard2.1，不依赖 UnityEngine / Silk.NET
│   ├── LogicCore.csproj
│   ├── Actor/                # 玩家规则与物理/显隐接口
│   ├── CameraMotion/         # 相机运动规则
│   ├── CreatShadow/          # 影子生成与投影数学
│   ├── Data/                 # 纯 C# 配置与数据表（System.Numerics 数值类型）
│   ├── Game/                 # 游戏状态管理
│   ├── Input/                # 输入快照
│   ├── MovableCaster/        # 可移动皮影规则
│   └── UI/                   # 对话与 UI 逻辑
├── UnityProject/             # Unity 6（6000.3.24f1）表现层
│   ├── Assets/Scripts/Presentation/   # 渲染、输入、场景、UI 适配
│   ├── Assets/Scripts/Data/           # ScriptableObject 配置壳与转换适配
│   └── Assets/Plugins/LogicCore.dll   # 共享逻辑程序集（随源码一起提交）
├── OpenGLProject/            # OpenGL 表现层（net8.0 + Silk.NET）
│   └── Graphics_Game/Graphics_Game.csproj  # ProjectReference → LogicCore.csproj
└── docs/
    ├── Architecture.md       # 共享架构总览与分支协作规则
    ├── LogicCore.md          # 逻辑层开发指南
    ├── DataContract.md       # 共享数据契约
    ├── unity/                # Unity 侧历史文档
    └── opengl/               # OpenGL 侧历史文档
```

## 打开与编译

### Unity 表现层

用 Unity Hub「添加项目」选择 **`UnityProject/`**（不是仓库根目录）。若误开根目录，Unity 会按空项目生成默认骨架。

### LogicCore（编辑即在此处）

用 Visual Studio 打开 `LogicCore/LogicCore.csproj`，或命令行编译：

```bash
dotnet build LogicCore/LogicCore.csproj -c Release
```

`OutputPath` 已指向 `../UnityProject/Assets/Plugins/`，编译即更新 DLL，无需手动复制。修改 LogicCore 后需同时提交源码与 `UnityProject/Assets/Plugins/LogicCore.dll`（含 Unity 生成的 `.meta`），保持两端同步。

### OpenGL 表现层

```bash
dotnet build OpenGLProject/Graphics_Game.sln -c Release
```

通过 `ProjectReference` 自动引用并编译 `LogicCore`。

## 开发约束

1. **逻辑唯一性**：游戏规则只在 `LogicCore` 实现一次，表现层不复写规则。
2. **依赖单向**：`LogicCore` 禁止引用 `UnityEngine`、`Silk.NET`、OpenGL API 或任何表现层类型；数值类型统一使用 `System.Numerics`（`Vector2` / `Vector3` / `Quaternion` / `Vector4`）。
3. **数据契约统一**：共享配置由 `LogicCore/Data` 定义，Unity `*_SO` 只负责序列化与 `ToConfig()` 适配，详见 `docs/DataContract.md`。
4. **分支切换前先关闭 Unity 编辑器**：Unity 打开 `UnityProject/` 时切换分支会因文件锁留下大量 `Library/` 残留。

更多细节见 `docs/Architecture.md`、`docs/LogicCore.md` 与 `docs/DataContract.md`。
