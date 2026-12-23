# 重构总览索引

> 面试前快速过一遍的入口。流程与权限见 `WORKFLOW.md`，写记录用 `TEMPLATE.md`，提问规则见 `INTERVIEWER.md`。
> 本文件只做导航，不立规矩；工程纪律以根目录 `AGENTS.md` 为准。

## 工作流文件

| 文件 | 用途 |
| --- | --- |
| `Docs/重构/WORKFLOW.md` | **Agent 每次先读**：角色定位、权限红线、5 阶段流程、记录授权 |
| `Docs/重构/TEMPLATE.md` | 每次重构记录的固定模板（阶段 3 落盘时使用） |
| `Docs/重构/INTERVIEWER.md` | 多维度技术面试官模式（阶段 4 使用） |
| `Docs/重构/00-index.md` | 本文件：重构总览索引 |

## 重构记录

| 编号 | 标题 | 日期 | 涉及脚本 | 状态 | 面试归档 |
| --- | --- | --- | --- | --- | --- |
| 01 | 统一 CastSpawn 数据入口 | 2026-12-24 | `EventCenter.cs`、`CastSpawn_SO.cs`、`CastSpawner.cs`、`CastIconList.cs` | 面试已完成 | 已归档（阶段 5） |

> 新记录由阶段 3 确认后按 `XX-简短名称.md` 新建并在此登记；面试反问默认不落盘，收到归档指令后才填写末列。

## 关联材料（面试前复习导航）

| 材料 | 位置 | 说明 |
| --- | --- | --- |
| 工程宪章 | `AGENTS.md` | 分层、asmdef、门禁、禁区、不建备份 |
| 注释规范 | `Docs/工程/注释规范.md` | 9 类注释纪律与预算口径 |
| 工程速查 | `Docs/工程/工程速查.md` | 真实路径索引（程序集、驱动入口、场景资源） |
| 门禁用法 | `Tools/README.md`、`Tools/compile-gate.ps1`、`Tools/comment-lint.ps1` | 唯一机器判据 |
| 项目总览 | `Docs/框架/Project_Overview.md` | 现有系统梳理 |
| 设计评审 | `Docs/框架/Design_Review.md` | 问题证据（D-xx / R-xx / U-xx） |
| 依赖分析 | `Docs/框架/Dependency_Analysis.md` | 模块依赖现状 |
| 重构计划 | `Docs/框架/Refactoring_Plan.md` | P0~P4 分阶段建议（**仅方案，不自动执行**） |

## 面试进度速览

| 轮次 | 对应记录 | 考察方向 | 理解程度 / 盲区 |
| --- | --- | --- | --- |
| 01 | `01-统一CastSpawn数据入口.md` | 生命周期与 active 门控、静态事件时序、组合根装配、下标契约、Resources 性能 | 方向与机制判断准确；API 参数语义与编译期/运行时类型边界需补强（详见记录 §3 总结） |
