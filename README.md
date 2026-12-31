# 个人博客项目

前后端分离的个人博客，包含前台浏览与后台管理。

## 技术栈

| 端 | 技术 |
|---|---|
| 后端 `API/` | ASP.NET Core Web API (.NET 11) + SqlSugar + SQL Server + Swagger + Serilog + JWT |
| 前端 `VUE/` | Vue3 + TypeScript + Vite + Element Plus + Vue Router + Pinia + Axios |

> 原计划使用 .NET 6，因本机仅安装 .NET 11 SDK 且 .NET 6 已停止支持，经确认改用 .NET 11。代码结构不变，如需迁移 .NET 6 只需修改 `BlogApi.csproj` 的 `TargetFramework` 并调整 JwtBearer 包版本。

## 功能

- 前台：文章列表（分页/分类/标签/关键词筛选）、文章详情（Markdown 渲染）、归档、站点统计、用户注册登录、评论与回复、点赞
- 后台：仪表盘统计、文章管理（Markdown 编辑/预览/草稿/置顶）、分类管理、标签管理、评论管理
- **RBAC 权限管理**：用户管理（新增/编辑/删除/重置密码/分配角色）、角色管理（分配菜单/按钮权限）、菜单管理（目录/页面/按钮三级粒度）；系统管理员 admin 固定拥有全部权限且禁止删除
- **修改密码**：所有登录用户可在前台用户菜单或后台顶栏自助修改密码（需验证旧密码）；管理员可在用户管理中重置他人密码

## 快速启动

### 1. 后端（端口 5000）

前提：本机 SQL Server 已启动（默认实例，Windows 集成认证）。

```bash
cd API
dotnet run
```

- 首次启动自动创建 `BlogDB` 数据库和全部表（SqlSugar CodeFirst），并写入种子数据
- Swagger：http://localhost:5000/swagger
- 日志：控制台 + `API/logs/blog-日期.log`（Serilog，按天滚动，保留 30 天）
- 连接串在 `API/appsettings.json`，如使用 SQL 账号认证请自行修改

### 2. 前端（端口 5173）

```bash
cd VUE
npm install
npm run dev
```

访问 http://localhost:5173 ，开发环境已配置 `/api` 代理到 `http://localhost:5000`。

生产构建：`npm run build`（含 vue-tsc 类型检查），产物在 `VUE/dist/`。

## 默认账号

| 角色 | 用户名 | 密码 |
|---|---|---|
| 管理员 | admin | admin123 |

登录后请及时修改密码；普通用户可在前台注册。

## 目录结构

```
API/
  Controllers/        Auth / Articles / Categories / Tags / Comments / Stats
  Models/             SqlSugar 实体（7 张表）
  Dtos/               请求 DTO（含校验）
  Common/             统一返回 ApiResult、JWT、密码哈希
  DbInitializer.cs    CodeFirst 建库建表 + 种子数据
  Program.cs          DI / JWT / Swagger / Serilog / CORS
VUE/
  src/api/            Axios 封装（token 注入、统一错误处理）+ 接口定义
  src/stores/         Pinia 用户 store
  src/router/         路由 + 管理员守卫
  src/layouts/        前台 / 后台布局
  src/views/front/    首页、详情、归档、登录、注册
  src/views/admin/    仪表盘、文章、分类、标签、评论管理
```

## 权限模型（RBAC）

- 表：`Blog_Role`（角色）、`Blog_Menu`（菜单/权限，type：0 目录 / 1 页面 / 2 按钮）、`Blog_RoleMenu`（角色↔菜单）、`Blog_UserRole`（用户↔角色），首次启动自动建表并初始化菜单树与内置超管角色
- 授权链路：用户 → 角色 → 菜单/按钮（权限码）；一个用户可分配多个角色，权限取并集
- 系统管理员 `admin`（及 `super_admin` 角色）固定拥有全部权限，不受分配限制
- 后端：接口标注 `[Permission("article:add")]` 等权限码，全局过滤器校验，越权返回 403
- 前端：登录后拉取 `/api/auth/menus` 获得自己的菜单树与权限码；侧边栏按菜单动态渲染，路由守卫按页面权限拦截，按钮通过 `userStore.hasPerm('xxx')` 控制显隐
- 使用方式：菜单管理维护页面/按钮 → 角色管理创建角色并勾选菜单树授权 → 用户管理为普通用户分配角色

## API 约定

- 统一返回 `{ code, message, data }`，`code=0` 表示成功
- 认证：`Authorization: Bearer <token>`；管理员接口要求 `Admin` 角色
- 分页返回 `{ total, items }`
