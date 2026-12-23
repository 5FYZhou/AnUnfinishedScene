# Tools · 工程门禁

> 状态：门禁从 CogworkDancers 工程迁入，判据已本地化为 `Unfinished.*` 命名空间 + 四层 asmdef（另含 Generated / Editor）+ `GameRoot` 单例。
> 2026-12-24 按 `AGENTS.md` 重封两份基线（`sealedAt: 00ff082`）：
> 6 个程序集、23 个手写 `.cs`，编译 0 error / 0 warning，注释 3,164 字符。日常改动照本页命令跑即可。

两个脚本、两份基线。**都在 `Assets/` 外运行，不参与编译**（不在任何 asmdef 目录下，不会进任何程序集）。

| 文件 | 作用 | 什么时候跑 |
|---|---|---|
| `comment-lint.ps1` | 注释守卫：预算（注释字符/文件）+ XML 标签白名单 + `verify` | 动过 `.cs`（哪怕只动注释） |
| `comment-budget.json` | 上者的预算表 + `tagAllow` 存量豁免 | **只由 `-Mode seal` 生成**，不要手改 |
| `compile-gate.ps1` | 编译门：按 asmdef 重扫文件表 → 每个程序集一个临时工程 → 0 error + 警告基线 + 边界/驱动守卫 | 每次交付前 |
| `compile-gate.json` | 上者的警告基线与守卫放行项 | **只由 `-Seal` 生成**，不要手改 |

## 常用命令

```bash
pwsh Tools/comment-lint.ps1                      # 判定（违规 exit 1）
pwsh Tools/comment-lint.ps1 -Mode report -Top 30 # 逐文件 预算/现值/余量/密度
pwsh Tools/comment-lint.ps1 -Mode tags           # 只查标签（含存量对比）
pwsh Tools/comment-lint.ps1 -Mode verify -Base <rev>   # 证明只改了注释
pwsh Tools/comment-lint.ps1 -Mode check -StagedOnly    # 只看本次改动的 .cs
pwsh Tools/comment-lint.ps1 -Mode seal           # 清理验收后重新封印预算

pwsh Tools/compile-gate.ps1                      # 守卫 + 生成 + 编译
pwsh Tools/compile-gate.ps1 -NoBuild             # 只跑守卫 + 生成工程
pwsh Tools/compile-gate.ps1 -Seal                # 修好存量偏差后重新封印基线
```

退出码统一：0 = 通过，1 = 有违规或前置检查失败。

## 三条约定

1. **基线只许封印，不许手改**。`comment-budget.json` / `compile-gate.json` 是"当前欠账"的凭证；
   手工调数字等于把自己的超标改成合法，正是这两个脚本要防的事。真要上调，跑 `seal` 让 diff 上看得见。
2. **只降不升**。修好一处就重新封印，让额度跟着变小；日常开发加功能不许顺手抬线。
3. **生成物不碰**。`comment-lint.ps1` 按目录名排除 `Generated/`（`Unfinished.Generated`，`InputSys.cs` 来自
   `InputSys.inputactions`），不要为生成物调预算。

## compile-gate 怎么判边界

六个 asmdef（`Foundation` / `Data` / `Logic` / `Presentation` / `Generated` / `Editor`）各编成一个程序集，
程序集之间的引用按 asmdef 的 `references` 连。于是**越层引用编译器自己就拦了**：
`Foundation` 里 `using Unfinished.Logic` 会直接报"找不到类型/命名空间"。

脚本补的是编译器看不到的两类：

- **asmdef 的 references 写反**：给 `Unfinished.Logic.asmdef` 加上 `Unfinished.Presentation`，编译器照样通过，
  分层却已经破了。脚本按「asmdef 所在目录 → 层序」核对方向，越层 FAIL。
- **游离文件**：`.cs` 不在任何 asmdef 目录下就会掉进 `Assembly-CSharp`，等于整层边界作废，同样 FAIL。
- **驱动入口**：只许 `Presentation/Root/GameRoot.cs` 声明 `Update` / `FixedUpdate`。
  场景根只实现 `Attach` / `FixedTick` / `RenderTick`，由 GameRoot 按 `Order` 分发。
  新增驱动点要改脚本里的 `$driverAllow` 并写明理由。

## 环境

需要 PowerShell 7（`pwsh`）。Windows PowerShell 5.1 不行——脚本用了
`[System.IO.Path]::GetRelativePath` 这类 7.x 才有的行为。
`compile-gate.ps1` 需要本机 `dotnet`（当前 9.0.201）与引擎的 DLL（由 Unity 生成的 csproj 的 HintPath 指向）。
每个程序集优先拿自己的 `Unfinished.*.csproj` 当参考模板；Unity 还没生成时退回 `Assembly-CSharp.csproj`
（编辑器脚本退回 `Assembly-CSharp-Editor.csproj`）。
