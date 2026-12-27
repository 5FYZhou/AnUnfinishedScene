#Git 
# 格式
```git
<type类型>[可选 scope作用域]: <必填 简短描述>

[可选 详细正文]

[可选 脚注]
```
> 示例
```git
feat: 新增用户登录功能
fix: 修复支付接口超时问题
```

# Type类型

| 类型         | 含义      | 使用场景                                |
| ---------- | ------- | ----------------------------------- |
| `feat`     | 新功能     | 新增页面、接口、功能模块                        |
| `fix`      | 修复 bug  | 修复线上 / 测试环境的问题                      |
| `docs`     | 文档修改    | 仅修改 README、注释、文档                    |
| `style`    | 格式调整    | 不影响代码逻辑的修改（空格、分号、格式化）               |
| `refactor` | 重构      | 既不是新增功能，也不是改 bug 的代码优化              |
| `test`     | 测试相关    | 新增 / 修改单元测试、e2e 测试                  |
| `chore`    | 构建 / 琐事 | 构建流程、工具配置、依赖更新（不影响业务）               |
| `build`    | 构建系统    | 修改 webpack/vite/gradle 等构建配置        |
| `ci`       | 持续集成    | 修改 CI/CD 配置（GitHub Actions、Jenkins） |
| `perf`     | 性能优化    | 提升代码性能、加载速度                         |
| `wip`      | 进行中     | Work In Progress 工作进行中              |
# Scope作用域
```git
feat(login): 新增短信登录
fix(api): 修复用户信息接口报错
refactor(utils): 优化工具函数
```

# Subject简短描述
- 简洁说明修改内容，**不超过 50 字符**
- 小写字母开头，**结尾不加标点**
- 动词开头，语义清晰

# Body详细正文
```git
fix(order): 修复订单重复提交问题

原因：用户快速点击按钮会触发多次请求
解决方案：添加防抖机制，限制3秒内只能提交一次
```

# Footer脚注
```git
feat(api): 重构用户接口

BREAKING CHANGE: 移除旧版/login接口，使用新接口/user/login
Closes #123
```

# 示例
 1. 日常最简提交（推荐）
```git
feat: 实现商品列表分页功能
fix: 修复首页图片加载失败
docs: 更新项目部署文档
```
 2. 带作用域的提交
```git
refactor(cart): 优化购物车计算逻辑
chore(deps): 更新axios版本
```
 3. 带破坏性变更的提交
```git
feat: 升级权限系统

BREAKING CHANGE: 旧版角色权限接口废弃，使用新接口
```